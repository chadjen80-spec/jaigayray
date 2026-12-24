mergeInto(LibraryManager.library, {
  MercurialzCopyText: function (ptr) {
    var text = UTF8ToString(ptr);
    if (navigator.clipboard && navigator.clipboard.writeText) navigator.clipboard.writeText(text).catch(function () {});
  },
  MercurialzDownload: function (namePtr, dataPtr, length) {
    var name = UTF8ToString(namePtr);
    var bytes = new Uint8Array(HEAPU8.subarray(dataPtr, dataPtr + length));
    var url = URL.createObjectURL(new Blob([bytes], { type: 'image/png' }));
    var a = document.createElement('a');
    a.href = url; a.download = name;
    document.body.appendChild(a); a.click(); a.remove();
    setTimeout(function () { URL.revokeObjectURL(url); }, 1000);
  }
});
