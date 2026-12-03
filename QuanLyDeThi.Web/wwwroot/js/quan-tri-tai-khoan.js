(() => {
    const form = document.querySelector("[data-form-tai-khoan]");
    if (!form) return;

    const vaiTro = form.elements.namedItem("VaiTro");
    const boMon = form.elements.namedItem("BoMonId");
    const khoiBoMon = form.querySelector("[data-khoi-bo-mon]");
    const tuyChon = form.querySelector("[data-bo-mon-tuy-chon]");

    function capNhatBoMon() {
        const daChonVaiTro = vaiTro.value !== "";
        const laKhaoThi = vaiTro.value === "KhaoThi";
        khoiBoMon.hidden = !daChonVaiTro;
        boMon.disabled = !daChonVaiTro;
        boMon.required = daChonVaiTro && !laKhaoThi;
        tuyChon.hidden = !laKhaoThi;
        boMon.options[0].text = laKhaoThi ? "Không gán ngành" : "-- Chọn ngành --";

    }

    vaiTro.addEventListener("change", capNhatBoMon);
    boMon.addEventListener("change", capNhatBoMon);
    capNhatBoMon();
})();
