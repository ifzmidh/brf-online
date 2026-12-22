// JS interop minimal untuk PDF dan pemicu download.
window.brfInterop = {
  createPdfObjectUrl: function (bytes) {
    const blob = new Blob([new Uint8Array(bytes)], { type: 'application/pdf' });
    return URL.createObjectURL(blob);
  },

  revokeObjectUrl: function (url) {
    if (url) {
      URL.revokeObjectURL(url);
    }
  },

  setCookie: function (name, value) {
    document.cookie = `${encodeURIComponent(name)}=${encodeURIComponent(value)};path=/;SameSite=Lax`;
  },

  deleteCookie: function (name) {
    document.cookie = `${encodeURIComponent(name)}=;path=/;expires=Thu, 01 Jan 1970 00:00:00 GMT;SameSite=Lax`;
  },

  downloadFromObjectUrl: function (fileName, objectUrl) {
    if (!objectUrl) return;
    const a = document.createElement('a');
    a.href = objectUrl;
    a.download = fileName;
    document.body.appendChild(a);
    a.click();
    a.remove();
  },

  downloadFromBytes: function (fileName, contentType, bytes) {
    const blob = new Blob([new Uint8Array(bytes)], { type: contentType });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = fileName;
    document.body.appendChild(a);
    a.click();
    a.remove();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
  }
};
