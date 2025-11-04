document.addEventListener("DOMContentLoaded", () => {
    // === DESKTOP ===
    const searchBar = document.querySelector(".search-bar");
    const searchInput = document.getElementById("search-input");
    const searchButton = document.getElementById("search-button");
    const searchResults = document.getElementById("search-results");

    // === MOBILE ===
    const mobileSearchBar = document.getElementById("mobile-search-bar");
    const mobileSearchInput = document.getElementById("mobile-search-input");
    const mobileSearchButton = document.getElementById("mobile-search-button");
    const mobileSearchToggle = document.getElementById("mobile-search-toggle");
    const mobileSearchClose = document.getElementById("mobile-search-close");
    const mobileSearchResults = document.getElementById("mobile-search-results");

    // === SLUG ===
    function generateSlug(str) {
        return str
            .replace(/đ/g, 'd')
            .replace(/Đ/g, 'd')
            .toLowerCase()
            .normalize("NFD").replace(/[\u0300-\u036f]/g, "")
            .replace(/[^a-z0-9\s-]/g, "")
            .replace(/\s+/g, "-")
            .replace(/-+/g, "-")
            .replace(/^-+|-+$/g, "");
    }

    function redirectSearch(q) {
        if (q.length >= 2) {
            window.location.href = `/tim-kiem?query=${encodeURIComponent(q)}`;
        }
    }

    // === DESKTOP EVENTS ===
    if (searchButton && searchInput) {
        searchButton.addEventListener("click", e => {
            e.preventDefault();
            if (!searchBar.classList.contains("active")) {
                searchBar.classList.add("active");
                searchInput.focus();
            } else {
                redirectSearch(searchInput.value.trim());
            }
        });

        searchInput.addEventListener("keypress", e => {
            if (e.key === "Enter") {
                e.preventDefault();
                redirectSearch(searchInput.value.trim());
            }
        });

        searchInput.addEventListener("input", () => {
            const q = searchInput.value.trim();
            if (q.length >= 2) {
                fetch(`/Search/SearchAjax?query=${encodeURIComponent(q)}`)
                    .then(res => res.json())
                    .then(data => {
                        searchResults.innerHTML = "";
                        if (data.success && data.data.length) {
                            data.data.forEach(comic => {
                                const item = document.createElement("div");
                                item.className = "result-item";
                                const slug = generateSlug(comic.comicName);

                                const chapter = comic.latestChapter
                                    ? `<div class="latest-chapter-sr">Chương ${comic.latestChapter.chapterNumber}</div>`
                                    : "";

                                item.innerHTML = `
                            <a href="/truyen-tranh/${slug}-${comic.comicId}" class="search-result-link">
                                <img src="/${comic.comicImage}" alt="${comic.comicName}">
                                <div class="search-text">
                                    <div class="comic-name-sr">${comic.comicName}</div>
                                    ${chapter}
                                </div>
                            </a>`;
                                searchResults.appendChild(item);
                            });
                            searchResults.style.display = "block";
                        } else {
                            searchResults.style.display = "none";
                        }
                    });
            } else {
                searchResults.style.display = "none";
            }
        });



    }

    // === MOBILE EVENTS ===
    if (mobileSearchToggle) {
        mobileSearchToggle.addEventListener("click", () => {
            mobileSearchBar.classList.add("active");
            mobileSearchInput.focus();
        });
    }

    if (mobileSearchClose) {
        mobileSearchClose.addEventListener("click", () => {
            mobileSearchBar.classList.remove("active");
            mobileSearchResults.style.display = "none"; // ẩn gợi ý khi đóng
        });
    }

    if (mobileSearchInput && mobileSearchButton) {
        mobileSearchButton.addEventListener("click", e => {
            e.preventDefault();
            redirectSearch(mobileSearchInput.value.trim());
        });

        mobileSearchInput.addEventListener("keypress", e => {
            if (e.key === "Enter") {
                e.preventDefault();
                redirectSearch(mobileSearchInput.value.trim());
            }
        });

        // Gợi ý tìm kiếm mobile
        mobileSearchInput.addEventListener("input", () => {
            const q = mobileSearchInput.value.trim();
            if (q.length >= 2) {
                fetch(`/Search/SearchAjax?query=${encodeURIComponent(q)}`)
                    .then(res => res.json())
                    .then(data => {
                        mobileSearchResults.innerHTML = "";
                        if (data.success && data.data.length) {
                            data.data.forEach(comic => {
                                const item = document.createElement("div");
                                item.className = "result-item";
                                const slug = generateSlug(comic.comicName);

                                const chapter = comic.latestChapter
                                    ? `<div class="latest-chapter-sr">Chương ${comic.latestChapter.chapterNumber}</div>`
                                    : "";

                                item.innerHTML = `
                            <a href="/truyen-tranh/${slug}-${comic.comicId}" class="search-result-link">
                                <img src="/${comic.comicImage}" alt="${comic.comicName}">
                                <div class="search-text">
                                    <div class="comic-name-sr">${comic.comicName}</div>
                                    ${chapter}
                                </div>
                            </a>`;
                                mobileSearchResults.appendChild(item);
                            });
                            mobileSearchResults.style.display = "block";
                        } else {
                            mobileSearchResults.style.display = "none";
                        }
                    });
            } else {
                mobileSearchResults.style.display = "none";
            }
        });


    }

    // USER MENU toggle (nếu có)
    const avatarContainer = document.querySelector('.user-avatar-container');
    const userMenu = document.querySelector('.user-menu');
    if (avatarContainer && userMenu) {
        avatarContainer.addEventListener('click', e => {
            e.stopPropagation();
            userMenu.classList.toggle('active');
        });

        document.addEventListener("click", (e) => {
            if (!avatarContainer.contains(e.target) && !userMenu.contains(e.target)) {
                userMenu.classList.remove('active');
            }
        });
    }

    // Đóng gợi ý mobile khi click ngoài
    document.addEventListener("click", e => {
        if (
            !mobileSearchInput.contains(e.target) &&
            !mobileSearchResults.contains(e.target)
        ) {
            mobileSearchResults.style.display = "none";
        }
    });
});
