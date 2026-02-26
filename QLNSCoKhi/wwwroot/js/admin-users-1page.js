(function () {
    const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;

    function ajax(opt) {
        opt.headers = opt.headers || {};
        if (token) opt.headers["X-CSRF-TOKEN"] = token;
        return $.ajax(opt);
    }

    function getErrorMessage(xhr, fallback) {
        return xhr?.responseJSON?.message || xhr?.responseJSON?.title || fallback;
    }

    function showToast(msg, type) {
        const kind = type || "success";
        const html = `
        <div class="alert alert-${kind} alert-dismissible fade show shadow-lg border-0" role="alert" style="border-left: 4px solid var(--accent) !important;">
          ${msg}
          <button type="button" class="btn-close btn-close-white" data-bs-dismiss="alert"></button>
        </div>`;
        $("#toastBox").html(html);
    }

    // ===== Modal helpers =====
    function openModal(title, html) {
        $("#adminModalTitle").text(title);
        $("#adminModalBody").html(html);

        const modalEl = document.getElementById("adminModal");
        const contentEl = modalEl?.querySelector(".modal-content");
        if (contentEl) contentEl.classList.add("g-login-modal");

        // IMPORTANT: không tạo instance mới mỗi lần (tránh treo/backdrop)
        bootstrap.Modal.getOrCreateInstance(modalEl).show();
    }

    function closeModal() {
        const el = document.getElementById("adminModal");
        if (!el) return;
        bootstrap.Modal.getOrCreateInstance(el).hide();
    }

    // Khi modal đóng: dọn trạng thái để không bị kẹt click / không logout được
    const modalEl = document.getElementById("adminModal");
    if (modalEl) {
        modalEl.addEventListener("hidden.bs.modal", function () {
            const contentEl = modalEl.querySelector(".modal-content");
            if (contentEl) contentEl.classList.remove("g-login-modal");

            // dọn backdrop nếu vì lý do nào đó vẫn còn
            document.querySelectorAll(".modal-backdrop").forEach(b => b.remove());
            document.body.classList.remove("modal-open");
            document.body.style.removeProperty("padding-right");
        });
    }

    // ===== Utils =====
    function esc(s) {
        return (s ?? "").toString()
            .replaceAll("&", "&amp;")
            .replaceAll("<", "&lt;")
            .replaceAll(">", "&gt;")
            .replaceAll('"', "&quot;")
            .replaceAll("'", "&#039;");
    }

    function badgeLocked(u) {
        return u.isLockedOut
            ? `<span class="badge bg-danger">Đang khóa đến:<br/>${esc(u.lockoutEndLocal || "")}</span>`
            : `<span class="badge" style="background-color: rgba(25, 135, 84, 0.2); color: #47cf73; border: 1px solid #198754;">Hoạt động</span>`;
    }

    // ĐÃ ĐỘ LẠI ROW HTML ĐỂ CÁC NÚT THÀNH ICON
    function rowHtml(u) {
        const roles = (u.roles || []).join(", ");
        return `
        <tr data-id="${esc(u.id)}">
          <td>${esc(u.email)}</td>
          <td><span class="badge bg-secondary text-light">${esc(roles)}</span></td>
          <td>${esc(u.fullName || "")}</td>
          <td>${esc(u.departmentName || "")}</td>
          <td>${esc(u.positionName || "")}</td>
          <td class="text-center">${badgeLocked(u)}</td>
          <td class="text-nowrap text-center">
            <div class="d-flex justify-content-center gap-2">
              <button class="btn btn-sm btn-outline-info btn-details" type="button" title="Chi tiết"><i class="bi bi-info-circle"></i></button>
              <button class="btn btn-sm btn-outline-warning btn-edit" type="button" title="Sửa"><i class="bi bi-pencil-square"></i></button>
              <button class="btn btn-sm btn-outline-success btn-role" type="button" title="Gán Role"><i class="bi bi-shield-lock"></i></button>
              <button class="btn btn-sm btn-outline-light btn-resetpw" type="button" title="Reset Mật khẩu"><i class="bi bi-key"></i></button>
              <button class="btn btn-sm btn-outline-secondary btn-lock" type="button" title="Khóa / Mở Khóa"><i class="bi bi-lock"></i></button>
              <button class="btn btn-sm btn-outline-danger btn-delete" type="button" title="Xóa"><i class="bi bi-trash"></i></button>
            </div>
          </td>
        </tr>`;
    }

    // ===== API actions =====
    async function loadList() {
        const res = await ajax({ url: "/api/admin-users", method: "GET" });
        const tbody = $("#userTbody");
        tbody.empty();
        (res.data || []).forEach(u => tbody.append(rowHtml(u)));
    }

    async function showDetails(userId) {
        const res = await ajax({ url: `/api/admin-users/${encodeURIComponent(userId)}`, method: "GET" });
        const d = res.data;

        openModal("Chi tiết User", `
        <div class="mb-3"><label class="text-muted small">Email</label><div class="fw-bold">${esc(d.email)}</div></div>
        <div class="mb-3"><label class="text-muted small">Role</label><div class="fw-bold text-warning">${esc((d.roles || []).join(", "))}</div></div>
        <div class="mb-3"><label class="text-muted small">Trạng thái</label><div>${d.isLockedOut ? "<span class='text-danger'>Đang khóa</span>" : "<span class='text-success'>Hoạt động</span>"}</div></div>
        ${d.isLockedOut ? `<div class="mb-3"><label class="text-muted small">Khóa đến</label><div>${esc(d.lockoutEndLocal || "")}</div></div>` : ""}
        <div class="mb-3"><label class="text-muted small">Họ tên</label><div class="fw-bold">${esc(d.fullName || "")}</div></div>
        <div class="mb-3"><label class="text-muted small">Mã NV</label><div>${esc(d.employeeCode || "")}</div></div>
        <div class="mb-3"><label class="text-muted small">Phòng ban</label><div>${esc(d.departmentName || "")}</div></div>
        <div class="mb-3"><label class="text-muted small">Chức vụ</label><div>${esc(d.positionName || "")}</div></div>
        <div class="text-end border-top border-secondary pt-3 mt-4">
          <button class="btn btn-outline-secondary" type="button" data-bs-dismiss="modal">Đóng</button>
        </div>
      `);
    }

    async function showCreate() {
        openModal("Tạo User Mới", `
        <form id="frmCreate">
          <div class="mb-3">
            <label class="form-label text-muted">Email</label>
            <input class="form-control" name="email" placeholder="nhapemail@congty.com" autocomplete="off" required />
          </div>

          <div class="mb-3">
            <label class="form-label text-muted">Password</label>
            <input class="form-control" type="password" name="password" autocomplete="new-password" required />
          </div>

          <div class="mb-3">
            <label class="form-label text-muted">Role</label>
            <select class="form-select" name="role">
              <option>Admin</option>
              <option>HR</option>
              <option>CB</option>
              <option>QD</option>
              <option selected>NV</option>
            </select>
          </div>

          <div class="mb-3">
            <label class="form-label text-muted">Họ tên</label>
            <input class="form-control" name="fullName" required />
          </div>

          <div class="mb-3">
            <label class="form-label text-muted">Mã nhân viên</label>
            <input class="form-control" name="employeeCode" required />
          </div>

          <div class="mb-3">
            <label class="form-label text-muted">Trạng thái</label>
            <select class="form-select" name="isActive">
              <option value="true" selected>Đang hoạt động</option>
              <option value="false">Ngưng hoạt động</option>
            </select>
          </div>

          <div class="text-danger mb-3" id="createErr"></div>

          <div class="text-end border-top border-secondary pt-3 mt-4">
            <button class="btn btn-outline-secondary me-2" type="button" data-bs-dismiss="modal">Hủy</button>
            <button class="btn btn-primary btn-metal" type="submit"><i class="bi bi-check-circle me-1"></i> Tạo user</button>
          </div>
        </form>
      `);

        $("#frmCreate").off("submit").on("submit", async function (e) {
            e.preventDefault();
            $("#createErr").text("");

            const payload = {
                email: this.email.value,
                password: this.password.value,
                role: this.role.value,
                fullName: this.fullName.value,
                employeeCode: this.employeeCode.value,
                isActive: this.isActive.value === "true"
            };

            try {
                await ajax({
                    url: "/api/admin-users",
                    method: "POST",
                    contentType: "application/json",
                    data: JSON.stringify(payload)
                });
                closeModal();
                showToast("Đã tạo user thành công.", "success");
                await loadList();
            } catch (xhr) {
                $("#createErr").text(getErrorMessage(xhr, "Tạo user thất bại."));
            }
        });
    }

    async function showEdit(userId) {
        const res = await ajax({ url: `/api/admin-users/${encodeURIComponent(userId)}`, method: "GET" });
        const d = res.data;

        openModal("Sửa thông tin User", `
        <form id="frmEdit">
          <div class="mb-3">
            <label class="form-label text-muted">Họ tên</label>
            <input class="form-control" name="fullName" value="${esc(d.fullName || "")}" required />
          </div>

          <div class="mb-3">
            <label class="form-label text-muted">Mã NV</label>
            <input class="form-control" name="employeeCode" value="${esc(d.employeeCode || "")}" required />
          </div>

          <div class="form-check mb-3 mt-4">
            <input class="form-check-input" type="checkbox" id="chkActive" name="isActive" ${d.isActive ? "checked" : ""} />
            <label class="form-check-label text-muted" for="chkActive">
              Đang hoạt động
            </label>
          </div>

          <div class="text-danger mb-3" id="editErr"></div>

          <div class="text-end border-top border-secondary pt-3 mt-4">
            <button class="btn btn-outline-secondary me-2" type="button" data-bs-dismiss="modal">Hủy</button>
            <button class="btn btn-primary btn-metal" type="submit"><i class="bi bi-save me-1"></i> Lưu thay đổi</button>
          </div>
        </form>
      `);

        $("#frmEdit").off("submit").on("submit", async function (e) {
            e.preventDefault();
            $("#editErr").text("");

            const payload = {
                fullName: this.fullName.value,
                employeeCode: this.employeeCode.value,
                isActive: this.isActive.checked
            };

            try {
                await ajax({
                    url: `/api/admin-users/${encodeURIComponent(userId)}/employee`,
                    method: "PUT",
                    contentType: "application/json",
                    data: JSON.stringify(payload)
                });
                closeModal();
                showToast("Đã cập nhật thông tin thành công.", "success");
                await loadList();
            } catch (xhr) {
                $("#editErr").text(getErrorMessage(xhr, "Lỗi cập nhật."));
            }
        });
    }

    async function showRole(userId) {
        const res = await ajax({ url: `/api/admin-users/${encodeURIComponent(userId)}`, method: "GET" });
        const d = res.data;
        const current = (d.roles || [])[0] || "NV";

        const opt = (role) => `<option value="${role}" ${current === role ? "selected" : ""}>${role}</option>`;

        openModal("Gán Role", `
        <form id="frmRole">
          <div class="mb-3">
            <label class="form-label text-muted">Phân quyền (Role)</label>
            <select class="form-select" name="role">
              ${opt("Admin")}
              ${opt("HR")}
              ${opt("CB")}
              ${opt("QD")}
              ${opt("NV")}
            </select>
          </div>

          <div class="text-danger mb-3" id="roleErr"></div>

          <div class="text-end border-top border-secondary pt-3 mt-4">
            <button class="btn btn-outline-secondary me-2" type="button" data-bs-dismiss="modal">Hủy</button>
            <button class="btn btn-success" type="submit"><i class="bi bi-shield-check me-1"></i> Lưu Role</button>
          </div>
        </form>
      `);

        $("#frmRole").off("submit").on("submit", async function (e) {
            e.preventDefault();
            $("#roleErr").text("");

            try {
                await ajax({
                    url: `/api/admin-users/${encodeURIComponent(userId)}/role`,
                    method: "PUT",
                    contentType: "application/json",
                    data: JSON.stringify({ role: this.role.value })
                });
                closeModal();
                showToast("Đã gán role thành công.", "success");
                await loadList();
            } catch (xhr) {
                $("#roleErr").text(getErrorMessage(xhr, "Lỗi gán role."));
            }
        });
    }

    function resetPw(userId) {
        openModal("Reset mật khẩu", `
        <form id="frmPw">
          <div class="mb-3">
            <label class="form-label text-muted">Mật khẩu mới</label>
            <input class="form-control" name="pw" autocomplete="new-password" placeholder="Nhập mật khẩu mới" required />
          </div>

          <div class="text-danger mb-3" id="pwErr"></div>

          <div class="text-end border-top border-secondary pt-3 mt-4">
            <button class="btn btn-outline-secondary me-2" type="button" data-bs-dismiss="modal">Hủy</button>
            <button class="btn btn-warning" style="color:#000; font-weight:bold;" type="submit"><i class="bi bi-key-fill me-1"></i> Đổi mật khẩu</button>
          </div>
        </form>
      `);

        $("#frmPw").off("submit").on("submit", async function (e) {
            e.preventDefault();
            $("#pwErr").text("");

            try {
                await ajax({
                    url: `/api/admin-users/${encodeURIComponent(userId)}/reset-password`,
                    method: "POST",
                    contentType: "application/json",
                    data: JSON.stringify({ newPassword: this.pw.value })
                });
                closeModal();
                showToast("Đã reset mật khẩu thành công.", "success");
            } catch (xhr) {
                $("#pwErr").text(getErrorMessage(xhr, "Lỗi reset mật khẩu."));
            }
        });
    }

    async function showLock(userId) {
        const res = await ajax({ url: `/api/admin-users/${encodeURIComponent(userId)}`, method: "GET" });
        const d = res.data;

        openModal("Khóa/Mở khóa tài khoản", `
        <div class="mb-3"><label class="text-muted small">Tài khoản thao tác:</label><div class="fw-bold text-warning">${esc(d.email)}</div></div>

        <form id="frmLock">
          <div class="mb-3">
            <label class="form-label text-muted">Chế độ</label>
            <select name="mode" class="form-select" id="modeSelect">
              <option value="minutes">Khóa theo phút</option>
              <option value="hours">Khóa theo giờ</option>
              <option value="days" selected>Khóa theo ngày</option>
              <option value="until">Khóa đến ngày/giờ cụ thể</option>
              <option value="unlock">Mở khóa ngay</option>
            </select>
          </div>

          <div class="mb-3" id="durationBox">
            <label class="form-label text-muted">Thời lượng</label>
            <input name="duration" type="number" min="1" class="form-control" value="1" />
          </div>

          <div class="mb-3" id="untilBox" style="display:none;">
            <label class="form-label text-muted">Khóa đến (Thời gian cụ thể)</label>
            <input name="lockUntil" type="datetime-local" class="form-control" />
          </div>

          <div class="text-danger mb-3" id="lockErr"></div>

          <div class="text-end border-top border-secondary pt-3 mt-4">
            <button class="btn btn-outline-secondary me-2" type="button" data-bs-dismiss="modal">Hủy</button>
            <button class="btn btn-danger" type="submit"><i class="bi bi-exclamation-triangle me-1"></i> Xác nhận</button>
          </div>
        </form>
      `);

        const mode = document.getElementById("modeSelect");
        const durationBox = document.getElementById("durationBox");
        const untilBox = document.getElementById("untilBox");

        function toggleLockMode() {
            const v = mode.value;
            if (v === "until") {
                untilBox.style.display = "";
                durationBox.style.display = "none";
            } else if (v === "unlock") {
                untilBox.style.display = "none";
                durationBox.style.display = "none";
            } else {
                untilBox.style.display = "none";
                durationBox.style.display = "";
            }
        }

        mode.addEventListener("change", toggleLockMode);
        toggleLockMode();

        $("#frmLock").off("submit").on("submit", async function (e) {
            e.preventDefault();
            $("#lockErr").text("");

            const payload = { userId: userId, mode: this.mode.value };

            if (payload.mode === "until") {
                const v = this.lockUntil.value;
                if (!v) {
                    $("#lockErr").text("Vui lòng chọn thời điểm khóa.");
                    return;
                }
                payload.lockUntil = v;
            } else if (payload.mode !== "unlock") {
                const dur = parseInt(this.duration.value || "0", 10);
                if (!dur || dur < 1) {
                    $("#lockErr").text("Thời lượng phải >= 1.");
                    return;
                }
                payload.duration = dur;
            }

            try {
                await ajax({
                    url: "/api/admin-users/lock",
                    method: "POST",
                    contentType: "application/json",
                    data: JSON.stringify(payload)
                });
                closeModal();
                showToast("Đã cập nhật trạng thái khóa/mở khóa.", "success");
                await loadList();
            } catch (xhr) {
                $("#lockErr").text(getErrorMessage(xhr, "Lỗi khóa/mở khóa."));
            }
        });
    }

    function showDeleteConfirm(userId) {
        openModal("Xóa User", `
        <div class="alert alert-danger border-0">
          <i class="bi bi-exclamation-triangle-fill me-2"></i>
          Bạn chắc chắn muốn xóa user này? Hành động này <b>không thể hoàn tác</b>.
        </div>
        <div class="text-danger mb-3" id="delErr"></div>
        <div class="text-end border-top border-secondary pt-3 mt-4">
          <button class="btn btn-outline-secondary me-2" type="button" data-bs-dismiss="modal">Hủy</button>
          <button id="btnDelConfirm" class="btn btn-danger" type="button"><i class="bi bi-trash-fill me-1"></i> Xóa vĩnh viễn</button>
        </div>
      `);

        $("#btnDelConfirm").off("click").on("click", async function () {
            $("#delErr").text("");
            try {
                await ajax({ url: `/api/admin-users/${encodeURIComponent(userId)}`, method: "DELETE" });
                closeModal();
                showToast("Đã xóa user thành công.", "success");
                await loadList();
            } catch (xhr) {
                $("#delErr").text(getErrorMessage(xhr, "Xóa thất bại."));
            }
        });
    }

    // ===== Event bindings =====
    $(document).on("click", ".btn-details", function () { showDetails($(this).closest("tr").data("id")); });
    $(document).on("click", ".btn-edit", function () { showEdit($(this).closest("tr").data("id")); });
    $(document).on("click", ".btn-role", function () { showRole($(this).closest("tr").data("id")); });
    $(document).on("click", ".btn-resetpw", function () { resetPw($(this).closest("tr").data("id")); });
    $(document).on("click", ".btn-lock", function () { showLock($(this).closest("tr").data("id")); });
    $(document).on("click", ".btn-delete", function () { showDeleteConfirm($(this).closest("tr").data("id")); });

    $("#btnCreate").on("click", showCreate);

    // ===== Init =====
    $(async function () {
        try {
            await loadList();
        } catch {
            showToast("Không tải được danh sách user. Kiểm tra API /api/admin-users.", "danger");
        }
    });
})();