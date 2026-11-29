// Desbloqueio do audio no navegador.
//
// Os navegadores so deixam tocar som depois de uma interacao do usuario, e o
// runtime WebGL da Unity so escuta clique/toque (mousedown/touchstart) para
// isso. Como o jogo e todo jogado no teclado, sem este plugin o som nunca era
// liberado. Aqui a primeira tecla (ou clique) retoma o AudioContext da Unity e
// avisa o runtime para tocar os sons que ficaram pendentes (ex.: musica da abertura).
mergeInto(LibraryManager.library, {
  RumoAudioUnlockInit: function () {
    var unlock = function () {
      try {
        if (typeof WEBAudio === 'undefined' || !WEBAudio.audioContext) return;
        if (WEBAudio.audioContext.state !== 'running') {
          WEBAudio.audioContext.resume();
          // reaproveita o desbloqueio da propria Unity (toca o audio pendente)
          window.dispatchEvent(new MouseEvent('mousedown'));
        } else {
          window.removeEventListener('keydown', unlock, true);
          window.removeEventListener('pointerdown', unlock, true);
        }
      } catch (e) {}
    };
    window.addEventListener('keydown', unlock, true);
    window.addEventListener('pointerdown', unlock, true);
  }
});
