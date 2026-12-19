// Reports whether the browser lets Unity's audio play yet. Browsers keep the audio context suspended until the
// first click or key press; Unity resumes it then. Used by Game.Audio.WebAudioState.
mergeInto(LibraryManager.library, {
    WebAudioState_IsRunning: function () {
        if (typeof WEBAudio === "undefined" || !WEBAudio.audioContext) {
            // No Web Audio context to ask: behave as before rather than never play.
            return 1;
        }
        return WEBAudio.audioContext.state === "running" ? 1 : 0;
    }
});
