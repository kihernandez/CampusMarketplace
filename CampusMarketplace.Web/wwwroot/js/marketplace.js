export async function getListings(search, category, sort, page, pageSize = 24) {
    const url = new URL("api/listings", document.baseURI);
    url.search = new URLSearchParams({ search, category, sort, page, pageSize }).toString();

    const response = await fetch(url);
    if (!response.ok) {
        throw new Error(`Could not load listings (${response.status}).`);
    }

    return response.json();
}
