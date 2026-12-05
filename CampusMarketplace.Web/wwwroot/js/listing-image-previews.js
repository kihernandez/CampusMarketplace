document.addEventListener("change", (event) => {
    const input = event.target;
    if (!(input instanceof HTMLInputElement) || !input.matches('input[type="file"][data-image-previews]')) {
        return;
    }

    const preview = document.getElementById(input.dataset.imagePreviews);
    const images = preview.querySelector("[data-preview-images]");
    const status = preview.querySelector("[data-preview-status]");
    const files = Array.from(input.files);
    const maximum = Number(input.dataset.maximumImages);
    const error = files.length > maximum ? `Choose up to ${maximum} images.` : "";

    input.setCustomValidity(error);
    images.replaceChildren();
    preview.hidden = files.length === 0;
    status.textContent = error || "Selected images";

    if (error) {
        return;
    }

    files.forEach((file, index) => {
        const thumbnail = document.createElement("figure");
        thumbnail.className = "figure mb-0";
        thumbnail.style.width = "96px";

        const image = document.createElement("img");
        image.className = "rounded object-fit-cover";
        image.width = 96;
        image.height = 96;
        image.alt = file.name;

        const url = URL.createObjectURL(file);
        const releaseUrl = () => URL.revokeObjectURL(url);
        image.addEventListener("load", releaseUrl, { once: true });
        image.addEventListener("error", releaseUrl, { once: true });
        image.src = url;

        thumbnail.append(image);
        if (index === 0) {
            const caption = document.createElement("figcaption");
            caption.className = "figure-caption";
            caption.textContent = "Cover";
            thumbnail.append(caption);
        }

        images.append(thumbnail);
    });
});
