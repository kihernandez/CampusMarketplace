const imageUrlSelector = "[data-image-previews]";

function updateImagePreviews(input) {
    const preview = document.getElementById(input.dataset.imagePreviews);
    const images = preview.querySelector("[data-preview-images]");
    const status = preview.querySelector("[data-preview-status]");
    const links = input.value.split("\n").map(link => link.trim()).filter(Boolean);
    const maximum = Number(input.dataset.maximumImages);

    images.replaceChildren();
    preview.hidden = links.length === 0;
    status.textContent = "";

    if (!links.length) return;
    if (links.length > maximum) {
        status.textContent = `Enter up to ${maximum} image URLs.`;
        return;
    }

    const urls = [];
    for (const link of links) {
        const url = URL.canParse(link) ? new URL(link) : null;
        if (!url || url.protocol !== "https:" || url.username || url.password) {
            status.textContent = "Use direct HTTPS image URLs without credentials.";
            return;
        }
        urls.push(url.href);
    }

    status.textContent = urls.length === 1 ? "Image preview" : "Image previews";
    urls.forEach((url, index) => {
        const thumbnail = document.createElement("figure");
        thumbnail.className = "figure mb-0";
        thumbnail.style.width = "96px";

        const image = document.createElement("img");
        image.className = "rounded object-fit-cover";
        image.width = 96;
        image.height = 96;
        image.alt = `Image ${index + 1}`;
        image.referrerPolicy = "no-referrer";
        image.addEventListener("error", () => {
            status.textContent = "An image could not be loaded. Check that the link opens the image directly.";
        });
        image.src = url;

        thumbnail.append(image);
        if (index === 0 && maximum > 1) {
            const caption = document.createElement("figcaption");
            caption.className = "figure-caption";
            caption.textContent = "Cover";
            thumbnail.append(caption);
        }

        images.append(thumbnail);
    });
}

document.addEventListener("change", event => {
    if (event.target instanceof HTMLElement && event.target.matches(imageUrlSelector)) {
        updateImagePreviews(event.target);
    }
});

document.querySelectorAll(imageUrlSelector).forEach(updateImagePreviews);
