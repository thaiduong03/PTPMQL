// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

$(function () {
    var modalElement = document.getElementById("crudModal");
    if (!modalElement) {
        return;
    }

    var modal = bootstrap.Modal.getOrCreateInstance(modalElement);
    var $modalBody = $("#crudModalBody");
    var $modalTitle = $("#crudModalTitle");
    var $feedback = $("#ajaxFeedback");

    function showFeedback(message, isError) {
        var $alert = $("<div>")
            .addClass(isError ? "alert alert-danger" : "alert alert-success")
            .attr("role", isError ? "alert" : "status")
            .text(message);

        $feedback.empty().append($alert);
    }

    function prepareFormValidation() {
        var $form = $modalBody.find("form");
        if ($form.length && $.validator && $.validator.unobtrusive) {
            $.validator.unobtrusive.parse($form);
        }
    }

    function showModalError(message) {
        $modalBody.find(".ajax-request-error").remove();
        $("<div>")
            .addClass("alert alert-danger ajax-request-error")
            .attr("role", "alert")
            .text(message)
            .prependTo($modalBody);
    }

    function refreshResults() {
        var $results = $("#listResults");
        var refreshUrl = $results.data("refresh-url");
        if (!refreshUrl) {
            return $.Deferred().reject().promise();
        }

        return $.ajax({
            url: refreshUrl,
            method: "GET",
            headers: { "X-Requested-With": "XMLHttpRequest" }
        }).done(function (html) {
            $results.html(html);
        });
    }

    $(document).on("click", "[data-ajax-modal]", function (event) {
        event.preventDefault();

        var $link = $(this);
        $modalTitle.text($link.data("modal-title") || "Thông tin");
        $modalBody.html('<div class="text-center py-4"><div class="spinner-border" role="status"><span class="visually-hidden">Đang tải...</span></div></div>');
        modal.show();

        $.ajax({
            url: $link.attr("href"),
            method: "GET",
            headers: { "X-Requested-With": "XMLHttpRequest" }
        }).done(function (html) {
            $modalBody.html(html);
            prepareFormValidation();
        }).fail(function (xhr) {
            $modalBody.empty();
            showModalError(xhr.responseJSON && xhr.responseJSON.message
                ? xhr.responseJSON.message
                : "Không thể tải biểu mẫu. Vui lòng thử lại.");
        });
    });

    $(document).on("submit", "#crudModal form", function (event) {
        event.preventDefault();

        var form = this;
        var $form = $(form);
        if ($.validator && !$form.valid()) {
            return;
        }

        var $submit = $form.find(":submit");
        $submit.prop("disabled", true);

        // Form tải file (import Excel) cần gửi multipart bằng FormData.
        var isMultipart = ($form.attr("enctype") || "").toLowerCase() === "multipart/form-data";
        $.ajax({
            url: $form.attr("action"),
            method: ($form.attr("method") || "POST").toUpperCase(),
            data: isMultipart ? new FormData(form) : $form.serialize(),
            processData: !isMultipart,
            contentType: isMultipart ? false : "application/x-www-form-urlencoded; charset=UTF-8",
            headers: { "X-Requested-With": "XMLHttpRequest" }
        }).done(function (response) {
            if (response && typeof response === "object" && response.success) {
                modal.hide();
                showFeedback(response.message || "Đã lưu thay đổi.", false);
                refreshResults().fail(function () {
                    showFeedback("Đã lưu thành công nhưng không thể tải lại danh sách. Vui lòng làm mới trang.", true);
                });
                return;
            }

            $modalBody.html(response);
            prepareFormValidation();
        }).fail(function (xhr) {
            var message = xhr.responseJSON && xhr.responseJSON.message
                ? xhr.responseJSON.message
                : "Không thể lưu thay đổi. Vui lòng thử lại.";
            showModalError(message);
            $submit.prop("disabled", false);
        });
    });

    modalElement.addEventListener("hidden.bs.modal", function () {
        $modalBody.empty();
    });
});
