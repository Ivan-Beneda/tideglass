// A plain-text live region in the game document. No network or storage access.
mergeInto(LibraryManager.library, {
  TideglassAnnounce: function (message, slovak) {
    var status = document.getElementById('tide-status');
    if (!status) return;
    var language = slovak ? 'sk' : 'en';
    if (document.documentElement.lang !== language) {
      document.documentElement.lang = language;
      var controls = document.getElementById('controls');
      if (controls) controls.textContent = controls.getAttribute('data-' + language);
    }
    status.textContent = UTF8ToString(message);
  },
  TideglassPrefersLessMotion: function () {
    return window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 1 : 0;
  }
});
