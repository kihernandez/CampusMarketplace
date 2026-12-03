# CampusMarketplace
A Blazor-based student marketplace for buying, selling, and exchanging campus essentials.

## Marketplace listings API

`GET /api/listings` returns available listings. Anyone can browse without signing in.

| Optional query parameter | Behavior |
| --- | --- |
| `search` | Case-insensitive text search across the name and description, up to 200 characters |
| `category` | `Textbooks`, `Electronics`, `Accessories`, `Furniture`, or `Other`. Omit for all categories |
| `sort` | `newest` (default), `oldest`, `priceAsc`, or `priceDesc` |
| `page` | Page number, starting at 1 |
| `pageSize` | Items per page, from 1 to 100. Defaults to 24 |

Example request

```http
GET /api/listings?search=programming&category=Textbooks&sort=priceAsc&page=1&pageSize=12
```

Example response

```json
{
  "items": [
    {
      "id": 42,
      "name": "Programming Textbook",
      "description": "Includes practice exercises.",
      "price": 25.00,
      "category": "Textbooks",
      "condition": "Good",
      "createdAt": "2026-12-03T09:00:00+00:00",
      "coverImageUrl": "/api/listings/42/image"
    }
  ],
  "page": 1,
  "pageSize": 12,
  "totalCount": 1
}
```

`totalCount` counts all matches before pagination. Searches without matches and pages past the end return an empty `items` array. Invalid query values return HTTP 400.

Use `coverImageUrl` as an image source relative to the API origin. It is `null` when a listing has no image. The image endpoint returns HTTP 404 when the image is missing or the listing is no longer available.
