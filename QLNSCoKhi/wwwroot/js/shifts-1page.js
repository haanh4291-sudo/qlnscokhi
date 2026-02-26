(function () {
    const isHR = !!window.__isHR;

    function ajax(opt) {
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
          ${esc(msg)}
          <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
        </div>`);
    }

    function openModal(title, html) {
        $("#shiftModalTitle").text(title);
        $("#shiftModalBody").html(html);
        bootstrap.Modal.getOrCreateInstance(document.getElementById("shiftModal")).show();
    }

    function closeModal() {
        bootstrap.Modal.getOrCreateInstance(document.getElementById("shiftModal")).hide();
    }

    function statusBadge(s) {
        return s.isActive
            ? `<span class="badge bg-success">Đang dùng</span>`
            : `<span class="badge bg-secondary">Ngừng</span>`;
    }

    function actionsHtml(s) {
        let html = `<a class="btn btn-sm btn-outline-info btn-details" href="javascript:void(0)">Chi tiết</a>`;
        if (!isHR) return html;

        html += `
        <a class="btn btn-sm btn-outline-primary btn-edit" href="javascript:void(0)">Sửa</a>
        <a class="btn btn-sm ${s.isActive ? "btn-outline-danger" : "btn-outline-success"} btn-toggle" href="javascript:void(0)">
          ${s.isActive ? "Ngừng" : "Mở lại"}
        </a>
      `;

        if (!s.isActive) {
            html += ` <a class="btn btn-sm btn-danger btn-harddel" href="javascript:void(0)">Xóa hẳn</a>`;
        }

        return html;
    }

    function rowHtml(s) {
        return `
        <tr data-id="${s.id}">
          <td>${esc(s.code)}</td>
          <td>${esc(s.name)}</td>
          <td>${esc(s.startTime)}</td>
          <td>${esc(s.endTime)}</td>
          <td>${statusBadge(s)}</td>
          <td class="text-nowrap">${actionsHtml(s)}</td>
        </tr>`;
    }

    async function loadList() {
        const res = await ajax({ url: "/api/shifts", method: "GET" });
        $("#shiftTbody").empty();
        (res.data || []).forEach(s => $("#shiftTbody").append(rowHtml(s)));
    }

    async function showDetails(id) {
        const res = await ajax({ url: `/api/shifts/${id}`, method: "GET" });
        const d = res.data;

        openModal("Chi tiết ca làm", `
        <div class="mb-2"><b>Mã:</b> ${esc(d.code)}</div>
        <div class="mb-2"><b>Tên:</b> ${esc(d.name)}</div>
        <div class="mb-2"><b>Bắt đầu:</b> ${esc(d.startTime)}</div>
        <div class="mb-2"><b>Kết thúc:</b> ${esc(d.endTime)}</div>
        <div class="mb-2"><b>Trạng thái:</b> ${d.isActive ? "Đang dùng" : "Ngừng"}</div>

        <div class="text-end mt-3">
          <button class="btn btn-secondary" type="button" data-bs-dismiss="modal">Đóng</button>
        </div>
      `);
    }

    function showCreate() {
        openModal("Thêm ca làm", `
        <form id="frmCreateShift">
          <div class="mb-3">
            <label class="form-label">Mã</label>
            <input class="form-control" name="code" placeholder="CA4" />
          </div>

          <div class="mb-3">
            <label class="form-label">Tên ca</label>
            <input class="form-control" name="name" placeholder="Ca hành chính" />
          </div>

          <div class="row">
            <div class="col-md-6 mb-3">
              <label class="form-label">Bắt đầu (HH:mm)</label>
              <input class="form-control" name="startTime" placeholder="08:00" />
            </div>
            <div class="col-md-6 mb-3">
              <label class="form-label">Kết thúc (HH:mm)</label>
              <input class="form-control" name="endTime" placeholder="17:00" />
            </div>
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

        $("#frmCreateShift").on("submit", async function (e) {
            e.preventDefault();
            $("#createErr").text("");

            const payload = {
                code: this.code.value,
                name: this.name.value,
                startTime: this.startTime.value,
                endTime: this.endTime.value,
                isActive: this.isActive.value === "true"
            };

            try {
                await ajax({
                    url: "/api/shifts",
                    method: "POST",
                    contentType: "application/json",
                    data: JSON.stringify(payload)
                });

                closeModal();
                showToast("Đã thêm ca làm.", "success");
                await loadList();
            } catch (xhr) {
                $("#createErr").text(xhr.responseJSON?.message || `Lỗi ${xhr.status}`);
            }
        });
    }

    async function showEdit(id) {
        const res = await ajax({ url: `/api/shifts/${id}`, method: "GET" });
        const d = res.data;

        openModal("Sửa ca làm", `
        <form id="frmEditShift">
          <div class="mb-3">
            <label class="form-label">Mã</label>
            <input class="form-control" name="code" value="${esc(d.code)}" />
          </div>

          <div class="mb-3">
            <label class="form-label">Tên ca</label>
            <input class="form-control" name="name" value="${esc(d.name)}" />
          </div>

          <div class="row">
            <div class="col-md-6 mb-3">
              <label class="form-label">Bắt đầu (HH:mm)</label>
              <input class="form-control" name="startTime" value="${esc(d.startTime)}" />
            </div>
            <div class="col-md-6 mb-3">
              <label class="form-label">Kết thúc (HH:mm)</label>
              <input class="form-control" name="endTime" value="${esc(d.endTime)}" />
            </div>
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

        $("#frmEditShift").on("submit", async function (e) {
            e.preventDefault();
            $("#editErr").text("");

            const payload = {
                code: this.code.value,
                name: this.name.value,
                startTime: this.startTime.value,
                endTime: this.endTime.value,
                isActive: this.isActive.value === "true"
            };

            try {
                await ajax({
                    url: `/api/shifts/${id}`,
                    method: "PUT",
                    contentType: "application/json",
                    data: JSON.stringify(payload)
                });

                closeModal();
                showToast("Đã cập nhật ca làm.", "success");
                await loadList();
            } catch (xhr) {
                $("#editErr").text(xhr.responseJSON?.message || `Lỗi ${xhr.status}`);
            }
        });
    }

    async function toggleActive(id) {
        const res = await ajax({ url: `/api/shifts/${id}`, method: "GET" });
        const d = res.data;
        const next = !d.isActive;

        if (!confirm(next ? "Mở lại ca làm này?" : "Ngừng ca làm này?")) return;

        try {
            await ajax({
                url: `/api/shifts/${id}/set-active`,
                method: "PUT",
                contentType: "application/json",
                data: JSON.stringify({ isActive: next })
            });

            showToast(next ? "Đã mở lại ca làm." : "Đã ngừng ca làm.", "success");
            await loadList();
        } catch (xhr) {
            showToast(xhr.responseJSON?.message || `Lỗi ${xhr.status}`, "danger");
        }
    }

    async function hardDelete(id) {
        if (!confirm("XÓA HẲN ca làm này? Không thể hoàn tác!")) return;

        try {
            await ajax({ url: `/api/shifts/${id}`, method: "DELETE" });
            showToast("Đã xóa hẳn ca làm.", "success");
            await loadList();
        } catch (xhr) {
            showToast(xhr.responseJSON?.message || `Lỗi ${xhr.status}`, "danger");
        }
    }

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

    $("#btnCreateShift").on("click", function () {
        if (!isHR) return;
        showCreate();
    });

    $(async function () {
        try {
            await loadList();
        } catch (e) {
            showToast("Không tải được danh sách ca làm. Kiểm tra API /api/shifts", "danger");
        }
    });
})();