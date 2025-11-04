document.addEventListener("DOMContentLoaded", function () {
 
    document.getElementById('uploadUserImageIcon')?.addEventListener('click', function () {
        document.getElementById('UserImage')?.click();
    });

    document.getElementById('uploadCoverImageIcon')?.addEventListener('click', function () {
        document.getElementById('CoverUserImage')?.click();
    });


    function previewImage(event, previewId) {
        const file = event.target.files[0];
        if (!file) return;

        const reader = new FileReader();
        reader.onload = function (e) {
            const imgElement = document.getElementById(previewId);
            if (imgElement) {
                imgElement.src = e.target.result;
            }
        };
        reader.readAsDataURL(file);
    }

    document.getElementById('UserImage')?.addEventListener('change', function (event) {
        previewImage(event, 'userImagePreview');
    });

    document.getElementById('CoverUserImage')?.addEventListener('change', function (event) {
        previewImage(event, 'coverImagePreview');
    });

   
    const progressBar = document.querySelector('.progress-bar');
    const progressText = document.querySelector('.progress-text');

    if (progressBar && progressText) {
        const rawText = progressText.textContent || "";
        const progressPercentage = parseInt(rawText.replace('%', '').trim(), 10);

        let levelText = '';
        if (progressPercentage <= 30) levelText = 'Sơ Cấp';
        else if (progressPercentage <= 70) levelText = 'Trung Cấp';
        else levelText = 'Viên Mãn';

        progressText.textContent = `${progressPercentage}% - ${levelText}`;
    }
});