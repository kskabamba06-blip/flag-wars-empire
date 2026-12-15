// Films a part of the game's picture in the browser, with the war music, and then shows the video with a button to save or share it.
mergeInto(LibraryManager.library, {
  $WarsMovie: { now: null },

  WarsMovieBegin__deps: ['$WarsMovie'],
  WarsMovieBegin: function (x, y, w, h, tall, namePtr, musicPtr, size, seconds) {
    try {
      if (WarsMovie.now) return 0;
      var name = UTF8ToString(namePtr), game = Module.canvas;
      if (!window.MediaRecorder || !HTMLCanvasElement.prototype.captureStream) return 0;
      var kind = ['video/mp4;codecs=avc1.4D0028,mp4a.40.2', 'video/mp4;codecs=avc1.4D0028,opus', 'video/mp4', 'video/webm;codecs=vp9,opus', 'video/webm;codecs=vp8,opus', 'video/webm']
        .find(function (k) { return MediaRecorder.isTypeSupported(k); });
      if (!kind) return 0;
      var big = Math.min(w, h) >= 900 ? 1080 : 720, picture = document.createElement('canvas');
      picture.width = tall ? big : big * 16 / 9;
      picture.height = tall ? big * 16 / 9 : big;
      var brush = picture.getContext('2d', { alpha: false });
      brush.imageSmoothingQuality = 'high';
      var stream = picture.captureStream(30), sound = null;
      if (size > 0) {
        try { // the music goes only into the video: the game plays its own
          var Ctx = window.AudioContext || window.webkitAudioContext;
          sound = new Ctx();
          var out = sound.createMediaStreamDestination(), soft = sound.createGain(), player = sound.createBufferSource();
          player.connect(soft);
          soft.connect(out);
          stream.addTrack(out.stream.getAudioTracks()[0]);
          if (sound.state === 'suspended') sound.resume();
          new OfflineAudioContext(2, 1, 44100).decodeAudioData(HEAPU8.slice(musicPtr, musicPtr + size).buffer, function (clip) {
            player.buffer = clip;
            player.loop = true;
            player.start();
            soft.gain.setValueAtTime(1, sound.currentTime + Math.max(0, seconds - 2.5));
            soft.gain.linearRampToValueAtTime(0, sound.currentTime + seconds - 0.2);
          }, function (e) { console.warn('The video has no music: ' + e); });
        } catch (e) { console.warn('The video has no music: ' + e); }
      }
      var parts = [], film = new MediaRecorder(stream, { mimeType: kind, videoBitsPerSecond: big === 1080 ? 12e6 : 7e6, audioBitsPerSecond: 160000 });
      var me = { x: x, y: y, w: w, h: h, game: game, brush: brush, picture: picture, film: film, sound: sound, stream: stream, name: name, broken: false };
      film.ondataavailable = function (e) { if (e.data && e.data.size) parts.push(e.data); };
      film.onerror = function () { me.broken = true; };
      me.hide = function () { // nothing moves while the page is hidden, so the film waits too
        if (film.state === 'recording' && document.hidden) { film.pause(); if (sound) sound.suspend(); }
        else if (film.state === 'paused' && !document.hidden) { film.resume(); if (sound) sound.resume(); }
      };
      document.addEventListener('visibilitychange', me.hide);
      me.finish = function (keep) {
        document.removeEventListener('visibilitychange', me.hide);
        var close = function () { stream.getTracks().forEach(function (t) { t.stop(); }); if (sound) sound.close(); };
        film.onstop = function () { close(); if (keep && parts.length) WarsMovie.show(new Blob(parts, { type: kind.split(';')[0] }), name + (kind.indexOf('mp4') > 0 ? '.mp4' : '.webm'), tall); };
        if (film.state !== 'inactive') film.stop(); else film.onstop();
      };
      film.start(1000);
      WarsMovie.now = me;
      return 1;
    } catch (e) { console.warn('No video: ' + e); return 0; }
  },

  $WarsMovie__postset: 'WarsMovie.show = ' + function (blob, name, tall) {
    var url = URL.createObjectURL(blob), box = document.createElement('div');
    box.id = 'movie';
    box.style.cssText = 'position:fixed;inset:0;z-index:50;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:12px;padding:12px;background:rgba(5,13,28,.94);color:#f2f5fc;font:17px system-ui,sans-serif';
    ['keydown', 'keyup', 'keypress'].forEach(function (k) { box.addEventListener(k, function (e) { e.stopPropagation(); }); });
    var title = document.createElement('strong');
    title.textContent = 'Your video is ready!';
    var video = document.createElement('video');
    video.src = url; video.controls = true; video.loop = true; video.playsInline = true;
    video.style.cssText = 'min-height:0;flex:0 1 auto;max-width:100%;max-height:calc(100vh - 130px);border-radius:10px;background:#000';
    var row = document.createElement('div');
    row.style.cssText = 'display:flex;flex-wrap:wrap;gap:10px;justify-content:center';
    var look = 'min-height:46px;padding:10px 24px;border:1px solid #22335a;border-radius:10px;font:600 17px system-ui,sans-serif;cursor:pointer;text-decoration:none;color:#f2f5fc;background:';
    var save = document.createElement('a');
    save.href = url; save.download = name; save.textContent = 'Save the video'; save.style.cssText = look + '#3373ff';
    row.appendChild(save);
    var file = null;
    try { file = new File([blob], name, { type: blob.type }); } catch (e) { }
    if (file && navigator.canShare && navigator.canShare({ files: [file] })) {
      var share = document.createElement('button');
      share.textContent = 'Share'; share.style.cssText = look + '#0e1a31';
      share.onclick = function () { navigator.share({ files: [file], title: 'Flag Wars: Empire' }).catch(function () { }); };
      row.appendChild(share);
    }
    var close = document.createElement('button');
    close.textContent = 'Close'; close.style.cssText = look + '#0e1a31';
    close.onclick = function () { video.pause(); box.remove(); URL.revokeObjectURL(url); };
    row.appendChild(close);
    box.appendChild(title); box.appendChild(video); box.appendChild(row);
    document.body.appendChild(box);
  } + ';',

  WarsMovieFrame__deps: ['$WarsMovie'],
  WarsMovieFrame: function () {
    var m = WarsMovie.now;
    if (!m || m.broken || m.film.state === 'inactive') return 0;
    // The picture reaches the page at the very end of this step, so it is filmed right after that.
    Promise.resolve().then(function () { m.brush.drawImage(m.game, m.x, m.y, m.w, m.h, 0, 0, m.picture.width, m.picture.height); });
    return 1;
  },

  WarsMovieEnd__deps: ['$WarsMovie'],
  WarsMovieEnd: function (keep) {
    var m = WarsMovie.now;
    WarsMovie.now = null;
    if (m) setTimeout(function () { m.finish(keep === 1); }, keep === 1 ? 150 : 0);
  }
});
