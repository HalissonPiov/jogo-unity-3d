#!/usr/bin/env bash
# Publica a build WebGL do jogo no branch gh-pages (GitHub Pages).
#
# Uso (na raiz do projeto):
#   tools/publicar_github_pages.sh            # publica a build que ja esta em Build/WebGL
#   tools/publicar_github_pages.sh --build    # gera a build antes (a Unity precisa estar FECHADA)
#
# O branch gh-pages so contem os arquivos do jogo (index.html, Build/,
# TemplateData/). O codigo continua no main. Cada execucao cria um commit novo
# em gh-pages e faz o push (o Git pode pedir usuario e token do GitHub).
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
BUILD="$ROOT/Build/WebGL"
UNITY="${UNITY:-$HOME/Unity/Hub/Editor/2022.3.50f1/Editor/Unity}"
cd "$ROOT"

if [[ "${1:-}" == "--build" ]]; then
  echo ">> Gerando a build WebGL (alguns minutos)..."
  "$UNITY" -batchmode -quit -projectPath "$ROOT" -executeMethod BuildScript.BuildWebGL \
           -buildPath "$BUILD" -logFile "$ROOT/Build/webgl_build.log" \
    || { echo "!! A build falhou. Veja Build/webgl_build.log (a Unity estava aberta? o modulo WebGL esta instalado?)"; exit 1; }
fi

if [[ ! -f "$BUILD/index.html" ]]; then
  echo "!! Nao achei $BUILD/index.html."
  echo "   Gere a build pelo menu 'Rumo à Formatura > Gerar build WebGL (GitHub Pages)' na Unity"
  echo "   ou rode: tools/publicar_github_pages.sh --build"
  exit 1
fi

WT="$(mktemp -d)"
trap 'git -C "$ROOT" worktree remove --force "$WT" >/dev/null 2>&1 || true; rm -rf "$WT"' EXIT

echo ">> Preparando o branch gh-pages..."
if git ls-remote --exit-code --heads origin gh-pages >/dev/null 2>&1; then
  git fetch -q origin +refs/heads/gh-pages:refs/remotes/origin/gh-pages
  git worktree add -q -B gh-pages "$WT" origin/gh-pages
elif git show-ref --verify --quiet refs/heads/gh-pages; then
  git worktree add -q "$WT" gh-pages
else
  git worktree add -q --orphan -b gh-pages "$WT"
fi

# troca todo o conteudo pela build nova
find "$WT" -mindepth 1 -maxdepth 1 ! -name .git -exec rm -rf {} +
cp -r "$BUILD"/. "$WT"/
touch "$WT/.nojekyll"   # o Pages serve os arquivos como estao, sem processar com Jekyll

cd "$WT"
git add -A
if git diff --cached --quiet; then
  echo ">> A build nao mudou desde a ultima publicacao."
else
  git commit -q -m "Publica a versão WebGL do jogo ($(date '+%Y-%m-%d %H:%M'))"
  echo ">> Commit criado em gh-pages."
fi

echo ">> Enviando para o GitHub..."
git push -u origin gh-pages

URL="$(git -C "$ROOT" remote get-url origin | sed -E 's#(git@github.com:|https://github.com/)##; s#\.git$##')"
echo
echo ">> Pronto! Se for a primeira vez, ative o Pages em:"
echo "   https://github.com/$URL/settings/pages  (Branch: gh-pages, pasta / (root))"
OWNER="${URL%%/*}"
echo "   Endereco do jogo: https://${OWNER,,}.github.io/${URL#*/}/"
