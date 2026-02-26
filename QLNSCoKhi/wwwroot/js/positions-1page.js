(function () {
    const isHR = !!window.__isHR;

    function ajax(opt) {
        // ✅ không gửi X-CSRF-TOKEN
        return $.ajax(opt);
    }

    function esc(s) {
        return (s ?? "").toString()
            .replaceAll("&", "&amp;").replaceAll("<", "&lt;").replaceAll(">", "&gt;")
            .replaceAll('"', "&quot;").replaceAll("'", "&#039;");
    }

    function showToast(msg, type) {
        type = type || "success";
        $("#toastBox").html(`
      <div class="alert alert-${type} alert-dismissible fade show" role="alert">
        ${msg}
        <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
      </div>`);
    }

    function openModal(title, html) {
        $("#posModalTitle").text(title);
        $("#posModalBody").html(html);
        bootstrap.Modal.getOrCreateInstance(document.getElementById("posModal")).show();
    }

    function closeModal() {
        bootstrap.Modal.getOrCreateInstance(document.getElementById("posModal")).hide();
    }

    function statusBadge(p) {
        return p.isActive
            ? `<span class="badge bg-success">Đang dùng</span>`
            : `<span class="badge bg-secondary">Ngừng</span>`;
    }

    function actionsHtml(p) {
        // Admin vẫn xem Chi tiết; HR có thêm Sửa/Ngừng/Mở/Xóa hẳn
        let html = `
      <a class="btn btn-sm btn-outline-info btn-details" href="javascript:void(0)">Chi tiết</a>
    `;

        if (!isHR) return html;

        html += `
      <a class="btn btn-sm btn-outline-primary btn-edit" href="javascript:void(0)">Sửa</a>
      <a class="btn btn-sm ${p.isActive ? "btn-outline-danger" : "btn-outline-success"} btn-toggle" href="javascript:void(0)">
        ${p.isActive ? "Ngừng" : "Mở lại"}
      </a>
    `;

        // chỉ cho xóa hẳn khi đã ngừng
        if (!p.isActive) {
            html += ` <a class="btn btn-sm btn-danger btn-harddel" href="javascript:void(0)">Xóa hẳn</a>`;
        }

        return html;
    }

    function rowHtml(p) {
        return `
      <tr data-id="${p.id}">
        <td>${esc(p.name)}</td>
        <td>${esc(p.description || "")}</td>
        <td>${statusBadge(p)}</td>
        <td class="text-nowrap">${actionsHtml(p)}</td>
      </tr>`;
    }

    async function loadList() {
        const res = await ajax({ url: "/api/positions", method: "GET" });
        $("#posTbody").empty();
        (res.data || []).forEach(p => $("#posTbody").append(rowHtml(p)));
    }

    async function showDetails(id) {
        const res = await ajax({ url: `/api/positions/${id}`, method: "GET" });
        const d = res.data;

        openModal("Chi tiết chức vụ", `
      <div class="mb-2"><b>Tên:</b> ${esc(d.name)}</div>
      <div class="mb-2"><b>Mô tả:</b> ${esc(d.description || "")}</div>
      <div class="mb-2"><b>Trạng thái:</b> ${d.isActive ? "Đang dùng" : "Ngừng"}</div>
      <div class="mb-2"><b>Số nhân viên đang dùng:</b> ${d.employeeCount}</div>

      <div class="text-end mt-3">
        <button class="btn btn-secondary" type="button" data-bs-dismiss="modal">Đóng</button>
      </div>
    `);
    }

    function showCreate() {
        openModal("Thêm chức vụ", `
      <form id="frmCreatePos">
        <div class="mb-3">
          <label class="form-label">Tên</label>
          <input class="form-control" name="name" />
        </div>

        <div class="mb-3">
          <label class="form-label">Mô tả</label>
          <textarea class="form-control" name="description" rows="3"></textarea>
        </div>

        <div class="mb-3">
          <label class="form-label">Trạng thái</label>
          <select class="form-select" name="isActive">
            <option value="true" selected>Đang dùng</option>
            <option value="false">Ngừng</option>
          </select>
        </div>

        <div class="text-danger mb-2" id="createErr"></div>

        <button class="btn btn-primary" type="submit">Tạo</button>
        <button class="btn btn-secondary" type="button" data-bs-dismiss="modal">Hủy</button>
      </form>
    `);

        $("#frmCreatePos").on("submit", async function (e) {
            e.preventDefault();
            $("#createErr").text("");

            const payload = {
                name: this.name.value,
                description: this.description.value,
                isActive: this.isActive.value === "true"
            };

            try {
                await ajax({
                    url: "/api/positions",
                    method: "POST",
                    contentType: "application/json",
                    data: JSON.stringify(payload)
                });

                closeModal();
                showToast("Đã thêm chức vụ.", "success");
                await loadList();
            } catch (xhr) {
                $("#createErr").text(xhr.responseJSON?.message || `Lỗi ${xhr.status}`);
            }
        });
    }

    async function showEdit(id) {
        const res = await ajax({ url: `/api/positions/${id}`, method: "GET" });
        const d = res.data;

        openModal("Sửa chức vụ", `
      <form id="frmEditPos">
        <div class="mb-3">
          <label class="form-label">Tên</label>
          <input class="form-control" name="name" value="${esc(d.name)}" />
        </div>

        <div class="mb-3">
          <label class="form-label">Mô tả</label>
          <textarea class="form-control" name="description" rows="3">${esc(d.description || "")}</textarea>
        </div>

        <div class="mb-3">
          <label class="form-label">Trạng thái</label>
          <select class="form-select" name="isActive">
            <option value="true" ${d.isActive ? "selected" : ""}>Đang dùng</option>
            <option value="false" ${!d.isActive ? "selected" : ""}>Ngừng</option>
          </select>
        </div>

        <div class="text-danger mb-2" id="editErr"></div>

        <button class="btn btn-primary" type="submit">Lưu</button>
        <button class="btn btn-secondary" type="button" data-bs-dismiss="modal">Hủy</button>
      </form>
    `);

        $("#frmEditPos").on("submit", async function (e) {
            e.preventDefault();
            $("#editErr").text("");

            const payload = {
                name: this.name.value,
                description: this.description.value,
                isActive: this.isActive.value === "true"
            };

            try {
                await ajax({
                    url: `/api/positions/${id}`,
                    method: "PUT",
                    contentType: "application/json",
                    data: JSON.stringify(payload)
                });

                closeModal();
                showToast("Đã cập nhật chức vụ.", "success");
                await loadList();
            } catch (xhr) {
                $("#editErr").text(xhr.responseJSON?.message || `Lỗi ${xhr.status}`);
            }
        });
    }

    async function toggleActive(id) {
        const res = await ajax({ url: `/api/positions/${id}`, method: "GET" });
        const d = res.data;
        const next = !d.isActive;

        if (!confirm(next ? "Mở lại chức vụ này?" : "Ngừng chức vụ này?")) return;

        try {
            await ajax({
                url: `/api/positions/${id}/set-active`,
                method: "PUT",
                contentType: "application/json",
                data: JSON.stringify({ isActive: next })
            });

            showToast(next ? "Đã mở lại chức vụ." : "Đã ngừng chức vụ.", "success");
            await loadList();
        } catch (xhr) {
            showToast(xhr.responseJSON?.message || `Lỗi ${xhr.status}`, "danger");
        }
    }

    async function hardDelete(id) {
        if (!confirm("XÓA HẲN chức vụ này? Không thể hoàn tác!")) return;

        try {
            await ajax({ url: `/api/positions/${id}`, method: "DELETE" });
            showToast("Đã xóa hẳn chức vụ.", "success");
            await loadList();
        } catch (xhr) {
            showToast(xhr.responseJSON?.message || `Lỗi ${xhr.status}`, "danger");
        }
    }

    // Events
    $(document).on("click", ".btn-details", function () {
        const id = $(this).closest("tr").data("id");
        showDetails(id);
    });

    $(document).on("click", ".btn-edit", function () {
        if (!isHR) return;
        const id = $(this).closest("tr").data("id");
        showEdit(id);
    });

    $(document).on("click", ".btn-toggle", function () {
        if (!isHR) return;
        const id = $(this).closest("tr").data("id");
        toggleActive(id);
    });

    $(document).on("click", ".btn-harddel", function () {
        if (!isHR) return;
        const id = $(this).closest("tr").data("id");
        hardDelete(id);
    });

    $("#btnCreatePos").on("click", function () {
        if (!isHR) return;
        showCreate();
    });

    // Init
    $(async function () {
        try {
            await loadList();
        } catch (e) {
            showToast("Không tải được danh sách chức vụ. Kiểm tra API /api/positions", "danger");
        }
    });
})();