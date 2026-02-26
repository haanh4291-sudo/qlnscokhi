(function () {
    const isHR = (window.__isHR === true || window.__isHR === "true");
    const $tbody = $("#deptTbody");
    const $modal = $("#deptModal");
    const modalEl = $modal[0];
    const bsModal = modalEl ? new bootstrap.Modal(modalEl) : null;

    function esc(s) {
        return (s ?? "").toString()
            .replaceAll("&", "&amp;")
            .replaceAll("<", "&lt;")
            .replaceAll(">", "&gt;")
            .replaceAll('"', "&quot;")
            .replaceAll("'", "&#039;");
    }

    function fmtDate(iso) {
        if (!iso) return "";
        const d = new Date(iso);
        const pad = (n) => (n < 10 ? "0" + n : "" + n);
        return `${pad(d.getDate())}/${pad(d.getMonth() + 1)}/${d.getFullYear()} ${pad(d.getHours())}:${pad(d.getMinutes())}`;
    }

    function toast(msg, type) {
        const cls = type ? `alert-${type}` : "alert-info";
        const html = `<div class="alert ${cls} alert-dismissible fade show" role="alert">
${esc(msg)}
<button type="button" class="btn-close" data-bs-dismiss="alert"></button>
</div>`;
        $("#toastBox").html(html);
        setTimeout(() => $(".alert").alert("close"), 3500);
    }

    function apiFail(xhr) {
        let msg = "Có lỗi xảy ra.";
        try {
            if (xhr.responseJSON?.message) msg = xhr.responseJSON.message;
            else if (xhr.responseText) msg = xhr.responseText;
        } catch { }
        toast(msg, "danger");
    }

    function openModal(title, bodyHtml) {
        $("#deptModalTitle").text(title);
        $("#deptModalBody").html(bodyHtml);
        bsModal?.show();
    }

    function formHtml(data, mode) {
        const d = data || {};
        const readonly = mode === "detail" ? "readonly" : "";
        const disabled = mode === "detail" ? "disabled" : "";
        const showSave = mode !== "detail";

        return `
<form id="deptForm">
  <input type="hidden" id="deptId" value="${d.id ?? ""}" />

  <div class="mb-3">
    <label class="form-label">Mã phòng ban</label>
    <input class="form-control" id="deptCode" value="${esc(d.code)}" ${readonly} />
  </div>

  <div class="mb-3">
    <label class="form-label">Tên phòng ban</label>
    <input class="form-control" id="deptName" value="${esc(d.name)}" ${readonly} />
  </div>

  <div class="mb-3">
    <label class="form-label">Mô tả</label>
    <input class="form-control" id="deptDesc" value="${esc(d.description)}" ${readonly} />
  </div>

  <div class="form-check mb-3">
    <input class="form-check-input" type="checkbox" id="deptIsActive" ${d.isActive ? "checked" : ""} ${disabled} />
    <label class="form-check-label" for="deptIsActive">Đang dùng</label>
  </div>

  ${mode === "detail" ? `
    <div class="alert alert-info">
      Số nhân viên: <b>${d.employeeCount ?? 0}</b>
    </div>
  ` : ``}

  ${showSave ? `
    <button type="submit" class="btn btn-primary">${mode === "create" ? "Lưu" : "Cập nhật"}</button>
  ` : ``}
</form>`;
    }

    function getPayloadFromForm() {
        return {
            code: ($("#deptCode").val() || "").trim().toUpperCase(),
            name: ($("#deptName").val() || "").trim(),
            description: ($("#deptDesc").val() || "").trim() || null,
            isActive: $("#deptIsActive").is(":checked")
        };
    }

    function loadList() {
        $.get("/api/departments")
            .done(res => {
                if (!res || res.ok !== true) {
                    toast(res?.message || "Không tải được dữ liệu.", "danger");
                    return;
                }
                renderRows(res.data || []);
            })
            .fail(apiFail);
    }

    function renderRows(items) {
        $tbody.empty();

        if (!items.length) {
            $tbody.append(`<tr><td colspan="6" class="text-center">Không có dữ liệu</td></tr>`);
            return;
        }

        items.forEach(d => {
            const badge = d.isActive
                ? `<span class="badge bg-success">Đang dùng</span>`
                : `<span class="badge bg-secondary">Ngừng</span>`;

            let actions = `<a class="g-btn g-btn-outline btn-detail" href="javascript:void(0)" data-id="${d.id}">Chi tiết</a>`;

            if (isHR) {
                actions += ` <a class="g-btn g-btn-outline btn-edit" href="javascript:void(0)" data-id="${d.id}">Sửa</a> `;
                actions += ` <a class="g-btn g-btn-danger btn-toggle" href="javascript:void(0)" data-id="${d.id}" data-active="${d.isActive}">
${d.isActive ? "Ngừng" : "Mở lại"}
</a> `;
                if (!d.isActive) {
                    actions += ` <a class="g-btn g-btn-danger btn-harddelete" href="javascript:void(0)" data-id="${d.id}">Xóa hẳn</a>`;
                }
            }

            const row = `
<tr>
  <td>${esc(d.code)}</td>
  <td>${esc(d.name)}</td>
  <td>${esc(d.description)}</td>
  <td>${badge}</td>
  <td>${fmtDate(d.createdAt)}</td>
  <td class="text-nowrap">${actions}</td>
</tr>`;
            $tbody.append(row);
        });
    }

    function apiDetails(id, cb) {
        $.get(`/api/departments/${id}`)
            .done(res => {
                if (res?.ok) cb(res.data);
                else toast(res?.message || "Không lấy được chi tiết.", "danger");
            })
            .fail(apiFail);
    }

    function apiCreate(payload) {
        return $.ajax({
            url: "/api/departments",
            method: "POST",
            contentType: "application/json",
            data: JSON.stringify(payload)
        });
    }

    function apiUpdate(id, payload) {
        return $.ajax({
            url: `/api/departments/${id}`,
            method: "PUT",
            contentType: "application/json",
            data: JSON.stringify(payload)
        });
    }

    function apiSetActive(id, isActive) {
        return $.ajax({
            url: `/api/departments/${id}/set-active`,
            method: "PUT",
            contentType: "application/json",
            data: JSON.stringify({ isActive })
        });
    }

    function apiHardDelete(id) {
        return $.ajax({
            url: `/api/departments/${id}`,
            method: "DELETE"
        });
    }

    $(document).ready(function () {
        loadList();

        $("#btnCreateDept").on("click", function () {
            if (!isHR) return;
            openModal("Thêm phòng ban", formHtml({ isActive: true }, "create"));
        });

        $tbody.on("click", ".btn-detail", function () {
            const id = $(this).data("id");
            apiDetails(id, (data) => openModal("Chi tiết phòng ban", formHtml(data, "detail")));
        });

        $tbody.on("click", ".btn-edit", function () {
            const id = $(this).data("id");
            apiDetails(id, (data) => openModal("Sửa phòng ban", formHtml(data, "edit")));
        });

        $tbody.on("click", ".btn-toggle", function () {
            const id = $(this).data("id");
            const cur = ($(this).data("active") === true || $(this).data("active") === "true");
            const next = !cur;
            const msg = next ? "Mở lại phòng ban này?" : "Bạn chắc chắn muốn NGỪNG phòng ban này?";
            if (!confirm(msg)) return;

            apiSetActive(id, next)
                .done(res => {
                    if (res?.ok) {
                        toast(res.message || "Đã cập nhật trạng thái.", "success");
                        loadList();
                    } else toast(res?.message || "Không cập nhật được.", "danger");
                })
                .fail(apiFail);
        });

        $tbody.on("click", ".btn-harddelete", function () {
            const id = $(this).data("id");
            if (!confirm("Xóa hẳn phòng ban này khỏi DB?")) return;

            apiHardDelete(id)
                .done(res => {
                    if (res?.ok) {
                        toast(res.message || "Đã xóa hẳn.", "success");
                        loadList();
                    } else toast(res?.message || "Không xóa được.", "danger");
                })
                .fail(apiFail);
        });

        $("#deptModalBody").on("submit", "#deptForm", function (e) {
            e.preventDefault();
            if (!isHR) return;

            const id = ($("#deptId").val() || "").trim();
            const payload = getPayloadFromForm();

            if (!payload.code) { toast("Mã phòng ban không được để trống.", "warning"); return; }
            if (!payload.name) { toast("Tên phòng ban không được để trống.", "warning"); return; }

            const req = !id ? apiCreate(payload) : apiUpdate(id, payload);

            req.done(res => {
                if (res?.ok) {
                    toast(res.message || "Thành công.", "success");
                    bsModal?.hide();
                    loadList();
                } else toast(res?.message || "Thao tác thất bại.", "danger");
            }).fail(apiFail);
        });
    });
})();