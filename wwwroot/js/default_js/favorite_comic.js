$(document).ready(function () {
    $(".delete-favorite").on("click touchstart", function () {
        var comicId = $(this).data("id");
        var comicCard = $("#comic-" + comicId);

        $.ajax({
            url: "/Favorite/DeleteFavorite",
            type: "POST",
            data: { comicId: comicId },
            success: function (response) {
                if (response.success) {
                    comicCard.fadeOut(100, function () {
                        $(this).remove();
                        location.reload();
                    });
                }
            },
            error: function () {
               
                console.error("Lỗi khi kết nối đến máy chủ.");
            }
        });
    });
});
