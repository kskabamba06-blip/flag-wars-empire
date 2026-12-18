// The online game in the browser: one WebSocket to the rooms server. The game asks for new messages every frame.
mergeInto(LibraryManager.library, {
  $WarsNet: { socket: null, inbox: [], state: 0, error: '' }, // state: 0 closed, 1 opening, 2 open, 3 failed

  WarsNetOpen__deps: ['$WarsNet'],
  WarsNetOpen: function (urlPtr) {
    var url = UTF8ToString(urlPtr);
    try { if (WarsNet.socket) WarsNet.socket.close(); } catch (e) {}
    WarsNet.inbox = [];
    WarsNet.state = 1;
    WarsNet.error = '';
    try {
      var s = new WebSocket(url);
      WarsNet.socket = s;
      s.onopen = function () { if (WarsNet.socket === s) WarsNet.state = 2; };
      s.onmessage = function (e) { if (WarsNet.socket === s && typeof e.data === 'string') WarsNet.inbox.push(e.data); };
      s.onerror = function () { if (WarsNet.socket === s) { WarsNet.error = 'error'; } };
      s.onclose = function (e) { if (WarsNet.socket === s) { WarsNet.state = 3; if (!WarsNet.error) WarsNet.error = 'closed ' + e.code; } };
    } catch (e) { WarsNet.state = 3; WarsNet.error = String(e); }
  },

  WarsNetState__deps: ['$WarsNet'],
  WarsNetState: function () { return WarsNet.state; },

  WarsNetSend__deps: ['$WarsNet'],
  WarsNetSend: function (textPtr) {
    try { if (WarsNet.socket && WarsNet.state === 2) WarsNet.socket.send(UTF8ToString(textPtr)); } catch (e) {}
  },

  WarsNetNext__deps: ['$WarsNet'],
  WarsNetNext: function () {
    if (WarsNet.inbox.length === 0) return 0;
    var text = WarsNet.inbox.shift();
    var size = lengthBytesUTF8(text) + 1, ptr = _malloc(size);
    stringToUTF8(text, ptr, size);
    return ptr;
  },

  WarsNetFree: function (ptr) { _free(ptr); },

  // On a phone the game can't show its own keyboard, so the browser asks instead. Returns 0 when nothing was typed.
  WarsNetPrompt: function (questionPtr, nowPtr) {
    var text = window.prompt(UTF8ToString(questionPtr), UTF8ToString(nowPtr));
    if (text === null || text === undefined) return 0;
    var size = lengthBytesUTF8(text) + 1, ptr = _malloc(size);
    stringToUTF8(text, ptr, size);
    return ptr;
  },

  WarsNetClose__deps: ['$WarsNet'],
  WarsNetClose: function () {
    try { if (WarsNet.socket) WarsNet.socket.close(); } catch (e) {}
    WarsNet.socket = null;
    WarsNet.state = 0;
    WarsNet.inbox = [];
  },
});
