mergeInto(LibraryManager.library, {
    TowerBrowserLocale: function () {
        var tag = navigator.language || "en-US";
        var size = lengthBytesUTF8(tag) + 1;
        var ptr = _malloc(size);
        stringToUTF8(tag, ptr, size);
        return ptr;
    }
});
