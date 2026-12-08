window.guestCart = {
    load() {
        try {
            const stored = JSON.parse(localStorage.getItem("campusmarketplace-cart") ?? "[]");
            return Array.isArray(stored)
                ? [...new Set(stored.filter(id => Number.isInteger(id) && id > 0 && id <= 2147483647))].slice(0, 50)
                : [];
        } catch {
            return [];
        }
    },

    save(ids) {
        try {
            if (ids.length) {
                localStorage.setItem("campusmarketplace-cart", JSON.stringify(ids));
            } else {
                localStorage.removeItem("campusmarketplace-cart");
            }
        } catch {
            // The cart remains usable in the current session if storage is unavailable.
        }
    }
};
