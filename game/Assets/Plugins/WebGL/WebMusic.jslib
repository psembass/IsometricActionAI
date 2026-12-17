// Plays the original music files through Web Audio on Unity's own audio context, so the intro-to-loop seam and
// the loop's repeat are sample-exact (design D7 of background-music). Used by Game.Audio.WebMusic.
// State: 0 idle, 1 loading, 2 ready, 3 failed.
var LibraryWebMusic = {
    $WebMusicData: {
        state: 0,
        error: "",
        intro: null,
        loop: null,
        started: false
    },

    WebMusic_Load__deps: ["$WebMusicData"],
    WebMusic_Load: function (introUrlPtr, loopUrlPtr) {
        var data = WebMusicData;
        if (data.state !== 0) {
            return;
        }

        var ctx = (typeof WEBAudio !== "undefined") ? WEBAudio.audioContext : null;
        if (!ctx) {
            data.state = 3;
            data.error = "no Web Audio context";
            return;
        }

        var introUrl = UTF8ToString(introUrlPtr);
        var loopUrl = UTF8ToString(loopUrlPtr);
        data.state = 1;

        function fetchAndDecode(url) {
            if (!url) {
                return Promise.resolve(null);
            }
            return fetch(url).then(function (response) {
                if (!response.ok) {
                    throw new Error(url + ": HTTP " + response.status);
                }
                return response.arrayBuffer();
            }).then(function (bytes) {
                // Callback form: older Safari has no promise-returning decodeAudioData.
                return new Promise(function (resolve, reject) {
                    ctx.decodeAudioData(bytes, resolve, function (e) {
                        reject(new Error(url + ": cannot decode" + (e && e.message ? " (" + e.message + ")" : "")));
                    });
                });
            });
        }

        Promise.all([fetchAndDecode(introUrl), fetchAndDecode(loopUrl)]).then(function (buffers) {
            data.intro = buffers[0];
            data.loop = buffers[1];
            if (!data.intro && !data.loop) {
                throw new Error("no clips");
            }
            data.state = 2;
        }).catch(function (e) {
            data.state = 3;
            data.error = String(e && e.message ? e.message : e);
        });
    },

    WebMusic_State__deps: ["$WebMusicData"],
    WebMusic_State: function () {
        return WebMusicData.state;
    },

    WebMusic_Error__deps: ["$WebMusicData"],
    WebMusic_Error: function () {
        var text = WebMusicData.error || "";
        var size = lengthBytesUTF8(text) + 1;
        var buffer = _malloc(size);
        stringToUTF8(text, buffer, size);
        return buffer;
    },

    WebMusic_Now: function () {
        var ctx = (typeof WEBAudio !== "undefined") ? WEBAudio.audioContext : null;
        return ctx ? ctx.currentTime : 0;
    },

    WebMusic_SampleRate: function () {
        var ctx = (typeof WEBAudio !== "undefined") ? WEBAudio.audioContext : null;
        return ctx ? ctx.sampleRate : 0;
    },

    WebMusic_Samples__deps: ["$WebMusicData"],
    WebMusic_Samples: function (clip) {
        var buffer = clip === 0 ? WebMusicData.intro : WebMusicData.loop;
        return buffer ? buffer.length : 0;
    },

    WebMusic_Start__deps: ["$WebMusicData"],
    WebMusic_Start: function (introStart, loopStart, volume) {
        var data = WebMusicData;
        if (data.started || data.state !== 2) {
            return;
        }
        data.started = true;

        var ctx = WEBAudio.audioContext;
        var gain = ctx.createGain();
        gain.gain.value = volume;
        gain.connect(ctx.destination);

        if (data.intro) {
            var intro = ctx.createBufferSource();
            intro.buffer = data.intro;
            intro.connect(gain);
            intro.start(introStart);
        }

        if (data.loop) {
            var loop = ctx.createBufferSource();
            loop.buffer = data.loop;
            loop.loop = true;
            loop.loopStart = 0;
            loop.loopEnd = data.loop.duration;
            loop.connect(gain);
            loop.start(loopStart);
        }
    }
};

mergeInto(LibraryManager.library, LibraryWebMusic);
