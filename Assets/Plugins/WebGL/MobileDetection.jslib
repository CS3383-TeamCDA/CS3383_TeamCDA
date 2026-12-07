mergeInto(LibraryManager.library, {
    IsMobileBrowser: function () {
        var isMobile = /Android|iPhone|iPad|iPod/i.test(
            navigator.userAgent
        );

        var isIPad = navigator.platform === "MacIntel" &&
                     navigator.maxTouchPoints > 1;

        return (isMobile || isIPad) ? 1 : 0;
    }
});