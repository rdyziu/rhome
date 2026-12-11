window.smartHome = {
    getStorage: function (key) {
        return window.localStorage.getItem(key);
    },
    setStorage: function (key, value) {
        window.localStorage.setItem(key, value);
    },
    removeTokenFromAddress: function () {
        const url = new URL(window.location.href);
        url.hash = '';
        window.history.replaceState({}, document.title, url.toString());
    }
};
