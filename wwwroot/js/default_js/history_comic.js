$(document).ready(function () {
    $(".delete-history").on("click touchstart", function () {
        var comicId = $(this).data("id");
        var comicCard = $("#comic-" + comicId);

        $.ajax({
            url: "/History/DeleteHistory",
            type: "POST",
            data: { comicId: comicId },
            success: function (response) {
                if (response.success) {
                    comicCard.fadeOut(100, function () {
                        $(this).remove();
                        location.reload();
                    });
                } else {
                    alert(response.message);
                }
            },
            error: function () {
                console.error("Lỗi khi kết nối đến máy chủ.");
            }
        });
    });
});
