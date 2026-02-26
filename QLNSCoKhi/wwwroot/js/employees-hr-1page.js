(function () {
    const isHR = !!window.__isHR;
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
      <div class="alert alert-${kind} alert-dismissible fade show shadow-lg border-0" role="alert"
           style="border-left: 4px solid var(--accent) !important;">
        ${msg}
        <button type="button" class="btn-close btn-close-white" data-bs-dismiss="alert"></button>
      </div>`;
        $("#toastBox").html(html);
    }

    // ===== Modal helpers (giống admin-users-1page.js) =====
    function openModal(title, html) {
        $("#hrModalTitle").text(title);
        $("#hrModalBody").html(html);

        const modalEl = document.getElementById("hrModal");
        const contentEl = document.getElementById("hrModalContent");
        if (contentEl) contentEl.classList.add("g-login-modal");

        bootstrap.Modal.getOrCreateInstance(modalEl).show();
    }

    function closeModal() {
        const el = document.getElementById("hrModal");
        if (!el) return;
        bootstrap.Modal.getOrCreateInstance(el).hide();
    }

    // cleanup khi đóng modal (tránh kẹt backdrop)
    const modalEl = document.getElementById("hrModal");
    if (modalEl) {
        modalEl.addEventListener("hidden.bs.modal", function () {
            const contentEl = document.getElementById("hrModalContent");
            if (contentEl) contentEl.classList.remove("g-login-modal");
            document.querySelectorAll(".modal-backdrop").forEach(b => b.remove());
            document.body.classList.remove("modal-open");
            document.body.style.removeProperty("padding-right");
        });
    }

    function esc(s) {
        return (s ?? "").toString()
            .replaceAll("&", "&amp;")
            .replaceAll("<", "&lt;")
            .replaceAll(">", "&gt;")
            .replaceAll('"', "&quot;")
            .replaceAll("'", "&#039;");
    }

    let lookups = { departments: [], positions: [] };

    async function loadLookups() {
        const res = await ajax({ url: "/api/employees/lookups", method: "GET" });
        lookups = res.data || { departments: [], positions: [] };

        const dept = $("#deptId");
        const pos = $("#posId");

        dept.find("option:not(:first)").remove();
        pos.find("option:not(:first)").remove();

        (lookups.departments || []).forEach(d => dept.append(`<option value="${d.id}">${esc(d.name)}</option>`));
        (lookups.positions || []).forEach(p => pos.append(`<option value="${p.id}">${esc(p.name)}</option>`));
    }

    function statusBadge(e) {
        return e.isActive
            ? `<span class="badge bg-success">Đang hoạt động</span>`
            : `<span class="badge bg-secondary">Ngừng</span>`;
    }

    function rowHtml(e) {
        return `
      <tr data-id="${e.id}">
        <td>${esc(e.fullName || "")}</td>
        <td>${esc(e.employeeCode || "")}</td>
        <td>${esc(e.phoneNumber || "")}</td>
        <td>${esc(e.email || "")}</td>
        <td>${esc(e.departmentName || "")}</td>
        <td>${esc(e.positionName || "")}</td>
        <td>${statusBadge(e)}</td>
        <td class="text-nowrap">
          <div class="d-flex flex-wrap gap-2 justify-content-center">
            <button class="btn btn-sm btn-outline-info btn-details" type="button">Chi tiết</button>
            ${isHR ? `<button class="btn btn-sm btn-outline-warning btn-edit" type="button">Sửa</button>` : ""}
            ${isHR ? `<button class="btn btn-sm ${e.isActive ? "btn-outline-danger" : "btn-outline-success"} btn-toggle" type="button">
              ${e.isActive ? "Ngừng" : "Mở lại"}
            </button>` : ""}
          </div>
        </td>
      </tr>`;
    }

    async function loadList() {
        const q = $("#q").val();
        const deptId = $("#deptId").val();
        const posId = $("#posId").val();
        const active = $("#active").val();

        const params = new URLSearchParams();
        if (q) params.append("q", q);
        if (deptId) params.append("deptId", deptId);
        if (posId) params.append("posId", posId);
        if (active !== "") params.append("active", active);

        const res = await ajax({ url: `/api/employees?${params.toString()}`, method: "GET" });
        const tbody = $("#empTbody");
        tbody.empty();
        (res.data || []).forEach(e => tbody.append(rowHtml(e)));
    }

    async function showDetails(id) {
        const res = await ajax({ url: `/api/employees/${id}`, method: "GET" });
        const d = res.data;

        openModal("Chi tiết nhân viên", `
      <div class="mb-2"><b>Email:</b> ${esc(d.email || "")}</div>
      <div class="mb-2"><b>Họ tên:</b> ${esc(d.fullName || "")}</div>
      <div class="mb-2"><b>Mã NV:</b> ${esc(d.employeeCode || "")}</div>
      <div class="mb-2"><b>SĐT:</b> ${esc(d.phoneNumber || "")}</div>
      <div class="mb-2"><b>Phòng ban:</b> ${esc(d.departmentName || "")}</div>
      <div class="mb-2"><b>Chức vụ:</b> ${esc(d.positionName || "")}</div>
      <div class="mb-2"><b>Trạng thái:</b> ${d.isActive ? "Đang hoạt động" : "Ngừng"}</div>

      <div class="text-end border-top border-secondary pt-3 mt-3">
        <button class="btn btn-outline-secondary" type="button" data-bs-dismiss="modal">Đóng</button>
      </div>
    `);
    }

    function deptOptions(selectedId) {
        return (lookups.departments || []).map(d =>
            `<option value="${d.id}" ${String(d.id) === String(selectedId) ? "selected" : ""}>${esc(d.name)}</option>`
        ).join("");
    }

    function posOptions(selectedId) {
        return (lookups.positions || []).map(p =>
            `<option value="${p.id}" ${String(p.id) === String(selectedId) ? "selected" : ""}>${esc(p.name)}</option>`
        ).join("");
    }

    // ========= HR USERS LOOKUP =========
    async function searchHrUsers(q) {
        const res = await ajax({ url: `/api/hr-users?query=${encodeURIComponent(q || "")}`, method: "GET" });
        return res.data || [];
    }

    function renderUserPick(items) {
        if (!items.length) return `<div class="text-muted">Không tìm thấy user phù hợp (hoặc user đã có hồ sơ).</div>`;
        return `
      <div class="list-group">
        ${items.map(u => `
          <button type="button" class="list-group-item list-group-item-action pick-user"
                  data-id="${esc(u.id)}" data-email="${esc(u.email)}">
            <div class="fw-bold">${esc(u.email)}</div>
            <div class="small text-muted">${esc(u.id)}</div>
          </button>`).join("")}
      </div>`;
    }

    // ========= CREATE =========
    function showCreate() {
        openModal("Thêm nhân viên", `
      <form id="frmCreateEmp">
        <div class="mb-3">
          <label class="form-label text-muted">Tìm user theo Email (chưa có hồ sơ)</label>
          <div class="input-group">
            <input id="userSearch" class="form-control" placeholder="Nhập email để tìm..." autocomplete="off" />
            <button id="btnUserSearch" class="btn btn-outline-primary" type="button">Tìm</button>
          </div>
          <div class="form-text">Chọn 1 user → hệ thống tự fill UserId.</div>
        </div>

        <div class="mb-3">
          <label class="form-label text-muted">User đã chọn</label>
          <input class="form-control" name="emailDisplay" id="emailDisplay" disabled />
          <input type="hidden" name="userId" id="userId" />
        </div>

        <div class="row g-3">
          <div class="col-md-6">
            <label class="form-label text-muted">Họ tên</label>
            <input class="form-control" name="fullName" required />
          </div>

          <div class="col-md-6">
            <label class="form-label text-muted">Mã NV</label>
            <input class="form-control" name="employeeCode" />
          </div>

          <div class="col-md-6">
            <label class="form-label text-muted">SĐT</label>
            <input class="form-control" name="phoneNumber" />
          </div>

          <div class="col-md-6">
            <label class="form-label text-muted">Ngày sinh</label>
            <input class="form-control" type="date" name="dateOfBirth" />
          </div>

          <div class="col-md-6">
            <label class="form-label text-muted">Phòng ban</label>
            <select class="form-select" name="departmentId">
              <option value="">-- Chọn --</option>
              ${deptOptions(null)}
            </select>
          </div>

          <div class="col-md-6">
            <label class="form-label text-muted">Chức vụ</label>
            <select class="form-select" name="positionId">
              <option value="">-- Chọn --</option>
              ${posOptions(null)}
            </select>
          </div>

          <div class="col-md-6">
            <label class="form-label text-muted">Trạng thái</label>
            <select class="form-select" name="isActive">
              <option value="true" selected>Đang hoạt động</option>
              <option value="false">Ngừng</option>
            </select>
          </div>
        </div>

        <div class="mt-3" id="userPickBox"></div>
        <div class="text-danger mt-2" id="createErr"></div>

        <div class="text-end border-top border-secondary pt-3 mt-4">
          <button class="btn btn-outline-secondary me-2" type="button" data-bs-dismiss="modal">Hủy</button>
          <button class="btn btn-primary btn-metal" type="submit">Tạo hồ sơ</button>
        </div>
      </form>
    `);

        async function doSearch() {
            const q = $("#userSearch").val();
            const items = await searchHrUsers(q);
            $("#userPickBox").html(renderUserPick(items));
        }

        $("#btnUserSearch").on("click", doSearch);
        $("#userSearch").on("keydown", function (e) {
            if (e.key === "Enter") { e.preventDefault(); doSearch(); }
        });

        $(document).off("click.pickuser").on("click.pickuser", ".pick-user", function () {
            const id = $(this).data("id");
            const email = $(this).data("email");
            $("#userId").val(id);
            $("#emailDisplay").val(email);
            $("#userPickBox").html(`<div class="alert alert-success">Đã chọn: <b>${esc(email)}</b></div>`);
        });

        $("#frmCreateEmp").on("submit", async function (e) {
            e.preventDefault();
            $("#createErr").text("");

            const userId = $("#userId").val();
            if (!userId) { $("#createErr").text("Vui lòng tìm và chọn User trước."); return; }

            const payload = {
                userId: userId,
                fullName: this.fullName.value,
                employeeCode: this.employeeCode.value,
                phoneNumber: this.phoneNumber.value,
                dateOfBirth: this.dateOfBirth.value ? this.dateOfBirth.value : null,
                departmentId: this.departmentId.value ? parseInt(this.departmentId.value, 10) : null,
                positionId: this.positionId.value ? parseInt(this.positionId.value, 10) : null,
                isActive: this.isActive.value === "true"
            };

            try {
                await ajax({
                    url: "/api/employees",
                    method: "POST",
                    contentType: "application/json",
                    data: JSON.stringify(payload)
                });

                closeModal();
                showToast("Đã tạo hồ sơ nhân viên.", "success");
                await loadList();
            } catch (xhr) {
                $("#createErr").text(getErrorMessage(xhr, "Tạo thất bại."));
            }
        });

        // gợi ý: auto search rỗng để hiện top 20
        doSearch();
    }

    // ========= EDIT =========
    async function showEdit(id) {
        const res = await ajax({ url: `/api/employees/${id}`, method: "GET" });
        const d = res.data;

        openModal("Sửa nhân viên", `
      <form id="frmEditEmp">
        <div class="mb-2"><b>Email:</b> ${esc(d.email || "")}</div>

        <div class="row g-3 mt-1">
          <div class="col-md-6">
            <label class="form-label text-muted">Họ tên</label>
            <input class="form-control" name="fullName" value="${esc(d.fullName || "")}" required />
          </div>

          <div class="col-md-6">
            <label class="form-label text-muted">Mã NV</label>
            <input class="form-control" name="employeeCode" value="${esc(d.employeeCode || "")}" />
          </div>

          <div class="col-md-6">
            <label class="form-label text-muted">SĐT</label>
            <input class="form-control" name="phoneNumber" value="${esc(d.phoneNumber || "")}" />
          </div>

          <div class="col-md-6">
            <label class="form-label text-muted">Ngày sinh</label>
            <input class="form-control" type="date" name="dateOfBirth"
              value="${d.dateOfBirth ? new Date(d.dateOfBirth).toISOString().slice(0, 10) : ""}" />
          </div>

          <div class="col-md-6">
            <label class="form-label text-muted">Phòng ban</label>
            <select class="form-select" name="departmentId">
              <option value="">-- Chọn --</option>
              ${deptOptions(d.departmentId)}
            </select>
          </div>

          <div class="col-md-6">
            <label class="form-label text-muted">Chức vụ</label>
            <select class="form-select" name="positionId">
              <option value="">-- Chọn --</option>
              ${posOptions(d.positionId)}
            </select>
          </div>

          <div class="col-md-6">
            <label class="form-label text-muted">Trạng thái</label>
            <select class="form-select" name="isActive">
              <option value="true" ${d.isActive ? "selected" : ""}>Đang hoạt động</option>
              <option value="false" ${!d.isActive ? "selected" : ""}>Ngừng</option>
            </select>
          </div>
        </div>

        <div class="text-danger mt-2" id="editErr"></div>

        <div class="text-end border-top border-secondary pt-3 mt-4">
          <button class="btn btn-outline-secondary me-2" type="button" data-bs-dismiss="modal">Hủy</button>
          <button class="btn btn-primary btn-metal" type="submit">Lưu</button>
        </div>
      </form>
    `);

        $("#frmEditEmp").on("submit", async function (e) {
            e.preventDefault();
            $("#editErr").text("");

            const payload = {
                fullName: this.fullName.value,
                employeeCode: this.employeeCode.value,
                phoneNumber: this.phoneNumber.value,
                dateOfBirth: this.dateOfBirth.value ? this.dateOfBirth.value : null,
                departmentId: this.departmentId.value ? parseInt(this.departmentId.value, 10) : null,
                positionId: this.positionId.value ? parseInt(this.positionId.value, 10) : null,
                isActive: this.isActive.value === "true"
            };

            try {
                await ajax({
                    url: `/api/employees/${id}`,
                    method: "PUT",
                    contentType: "application/json",
                    data: JSON.stringify(payload)
                });

                closeModal();
                showToast("Đã cập nhật nhân viên.", "success");
                await loadList();
            } catch (xhr) {
                $("#editErr").text(getErrorMessage(xhr, "Lỗi cập nhật."));
            }
        });
    }

    // ========= TOGGLE ACTIVE =========
    async function toggleActive(id) {
        const res = await ajax({ url: `/api/employees/${id}`, method: "GET" });
        const d = res.data;

        const next = !d.isActive;
        if (!confirm(next ? "Mở lại hoạt động nhân viên?" : "Ngừng hoạt động nhân viên?")) return;

        try {
            await ajax({
                url: `/api/employees/${id}/set-active`,
                method: "PUT",
                contentType: "application/json",
                data: JSON.stringify({ isActive: next })
            });

            showToast(next ? "Đã mở lại hoạt động." : "Đã ngừng hoạt động.", "success");
            await loadList();
        } catch (xhr) {
            showToast(getErrorMessage(xhr, "Thao tác thất bại."), "danger");
        }
    }

    // ========= EVENTS =========
    $(document).on("click", ".btn-details", function () {
        showDetails($(this).closest("tr").data("id"));
    });

    $(document).on("click", ".btn-edit", function () {
        if (!isHR) return;
        showEdit($(this).closest("tr").data("id"));
    });

    $(document).on("click", ".btn-toggle", function () {
        if (!isHR) return;
        toggleActive($(this).closest("tr").data("id"));
    });

    $("#btnSearch").on("click", loadList);

    $("#btnReset").on("click", function () {
        $("#q").val("");
        $("#deptId").val("");
        $("#posId").val("");
        $("#active").val("true");
        loadList();
    });

    $("#q").on("keydown", function (e) {
        if (e.key === "Enter") loadList();
    });

    $("#btnCreateEmp").on("click", function () {
        if (!isHR) return;
        showCreate();
    });

    // ========= INIT =========
    $(async function () {
        try {
            await loadLookups();
            await loadList();
        } catch (e) {
            showToast("Không tải được dữ liệu. Kiểm tra API /api/employees, /api/employees/lookups, /api/hr-users", "danger");
        }
    });
})();