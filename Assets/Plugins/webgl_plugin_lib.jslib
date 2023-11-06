mergeInto(LibraryManager.library, {
  WEBGL_getQueryParam: function (name) {
    var jsString = Module.getQueryParam(UTF8ToString(name))

    var bufferSize = lengthBytesUTF8(jsString) + 1;
    var buffer = _malloc(bufferSize);
    stringToUTF8(jsString, buffer, bufferSize);
    return buffer;
  },
})
