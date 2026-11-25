(() => {
    "use strict";

    const storageKey = "quan-ly-de-thi:chu-de";
    const root = document.documentElement;

    try {
        if (localStorage.getItem(storageKey) === "dark") {
            root.dataset.bsTheme = "dark";
        }
    } catch {
        // Chế độ hiện tại vẫn dùng được nếu trình duyệt chặn lưu tùy chọn.
    }

    document.addEventListener("DOMContentLoaded", () => {
        const button = document.querySelector("[data-app-theme-toggle]");
        if (!button) return;

        const icon = button.querySelector("[data-app-theme-icon]");
        const label = button.querySelector("[data-app-theme-label]");

        function capNhatNut() {
            const dangBanDem = root.dataset.bsTheme === "dark";
            const cheDoTiepTheo = dangBanDem ? "Ban ngày" : "Ban đêm";
            icon.textContent = dangBanDem ? "\u2600\uFE0E" : "\u263E\uFE0E";
            label.textContent = cheDoTiepTheo;
            button.setAttribute("aria-label", `Chuyển sang giao diện ${cheDoTiepTheo}`);
        }

        button.addEventListener("click", () => {
            const cheDo = root.dataset.bsTheme === "dark" ? "light" : "dark";
            root.dataset.bsTheme = cheDo;
            capNhatNut();

            try {
                localStorage.setItem(storageKey, cheDo);
            } catch {
                // Đã đổi chế độ cho trang đang mở.
            }
        });

        capNhatNut();
        button.hidden = false;
    });
})();
