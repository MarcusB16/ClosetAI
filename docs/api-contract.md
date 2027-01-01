# ClosetAI API contract (v1)

This describes the API as the backend currently implements it. Update this file in the same change as any endpoint or shape.

The mobile app calls these endpoints through `HttpClosetApi` (`mobile/src/api/http/HttpClosetApi.ts`), which implements the `ClosetApi` interface (`mobile/src/api/ClosetApi.ts`).

## Conventions

- **Base path**: `/api`. Uploaded photos are served from `/media`, outside the base path.
- **Style**: REST for entities. Verb routes are used for actions: `items/analyze`, `outfits/style`, `outfits/{id}/refine`, `outfits/{id}/reject`, `outfits/{id}/try-on`, `demo/reset`.
- **Authentication**: none. There is a single implicit user.
- **JSON**: `camelCase` property names. Optional fields with no value are omitted from responses, not sent as `null`.
- **Enums**: `camelCase` strings, for example `"top"`, `"shirts"`, `"needsPhoto"`.
- **Dates**: `date` and `lastWorn` are `yyyy-MM-dd`, using the server's local date. `addedAt` and `createdAt` are ISO 8601 timestamps with an offset.
- **IDs**: opaque strings.
- **Request bodies**: `application/json`, except photo uploads.

### Errors

Errors use `application/problem+json` with `type`, `title`, `status`, `traceId` and, where relevant, `detail` or `errors`.

| Status | When |
|---|---|
| 400 | Invalid body, parameter or photo, or a closet that cannot be styled. Has `errors`, a map of field name to messages. |
| 404 | Unknown outfit, item, route or media file. For an unknown outfit or item, `detail` names it. |
| 405 | Route exists, but not for that method. |
| 415 | Wrong request `Content-Type`. |
| 500 | Unexpected server error. |
| 502 | The AI provider failed, declined, or returned an unusable answer. `title` is `"AI provider failure"`. |

The endpoint tables list only the statuses specific to each endpoint; 405, 415 and 500 can apply anywhere.

Keys in `errors` are not consistently cased. Model validation uses the C# property name (`"Formality"`), domain rules use camelCase (`"itemId"`, `"photo"`, `"closet"`), and JSON parsing errors use a JSON path (`"$.formality"`). Match keys case-insensitively, or just show the messages.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "Formality": ["The field Formality must be between 1 and 3."] },
  "traceId": "00-..."
}
```

### Photo uploads

Send `multipart/form-data` with one file in the field `photo`: JPEG or PNG, at most 10 MB (10 × 1024 × 1024 bytes). The format is detected from the file's contents, not its name or declared type. A missing, empty, oversized or unsupported photo returns 400.

### Media URLs

Uploaded photos are served by `GET /media/{fileName}`, with no authentication. `cutoutUri`, `personPhotoUri` and the try-on `imageUri` are absolute URLs built from the scheme and host of the current request.

An item's `imageUri` is different: it is stored and returned exactly as the client sent it, normally the `cutoutUri` from `items/analyze`. It therefore keeps the host used at upload time. The mobile client also accepts relative URLs and resolves them against its base URL.

## Shared types

`?` marks an optional field.

### Enums and fixed values

| Name | Values |
|---|---|
| `Slot` | `outer`, `top`, `bottom`, `shoes`, `acc` |
| `Category` | `shirts`, `pants`, `jackets`, `shoes`, `accessories`, `formal` |
| `TryOnStatus` | `ready`, `needsPhoto`, `failed` |
| `GarmentType` (a validated, case-sensitive string) | `tee`, `shirt`, `sweater`, `blazer`, `coat`, `jacket`, `pants`, `jeans`, `shorts`, `sneaker`, `derby`, `loafer`, `boot`, `watch`, `belt`, `sunglasses`, `scarf`, `beanie`, `tie`, `tote` |
| `Formality` (an integer) | `1` casual, `2` smart, `3` formal |

The mobile app's own type spells the try-on status `needs-photo`; its HTTP client converts from `needsPhoto`.

### Item

| Field | Type | Notes |
|---|---|---|
| `id` | string | |
| `name` | string | |
| `brand` | string | May be empty. |
| `category` | `Category` | |
| `slot` | `Slot` | |
| `type` | `GarmentType` | |
| `color` | string | Display color, normally `#RRGGBB`. The format is not validated. |
| `colorName` | string | |
| `formality` | `Formality` | |
| `fabric` | string | May be empty. |
| `size` | string | May be empty. |
| `timesWorn` | integer | |
| `addedAt` | timestamp | |
| `imageUri?` | string | If missing, the app draws the garment from `type` and `color`. |
| `variant?` | map of string to string | Drawing details, such as stripe color. |
| `price?` | number | |
| `lastWorn?` | date | |
| `keywords?` | string[] | |
| `rainOk?` | boolean | Suited to rain. |
| `noRain?` | boolean | Should not be worn in rain. |
| `seasons?` | string[] | Free text; the tagger uses `Spring`, `Summer`, `Fall`, `Winter`. |

### NewItem

`Item` without `id`, `timesWorn`, `lastWorn` and `addedAt`, which the server sets. The same fields are optional. `name`, `color` and `colorName` must not be empty; `brand`, `fabric` and `size` must be present but may be empty strings.

### ItemSuggestion

| Field | Type | Notes |
|---|---|---|
| `name` | string | |
| `category` | `Category` | |
| `colorName` | string | |
| `color` | string | `#RRGGBB` |
| `formality` | `Formality` | |
| `seasons` | string[] | |
| `cutoutUri` | string | URL of the stored photo. |
| `brand?` | string | |
| `fabric?` | string | |
| `slot?` | `Slot` | Always set by the current taggers. |
| `type?` | `GarmentType` | Always set by the current taggers. |

### Outfit

| Field | Type | Notes |
|---|---|---|
| `id` | string | |
| `title` | string | |
| `pieces` | `OutfitPieces` | |
| `saved` | boolean | |
| `createdAt` | timestamp | |
| `prompt?` | string | The request that produced it. Missing on today's outfit. |
| `note?` | string | Short explanation of the choices. |

### OutfitPieces

| Field | Type |
|---|---|
| `top`, `bottom`, `shoes` | string (item ID) |
| `acc` | string[] (item IDs; may be empty) |
| `outer?` | string (item ID) |

### Other response types

| Type | Fields |
|---|---|
| `StyleContext` | `date`: date, `weekday`: string (`"Monday"`), `tempF`: integer, `forecast`: string, `rain`: boolean |
| `Profile` | `onboarded`: boolean, `personPhotoUri?`: string |
| `WearEntry` | `date`: date, `outfitId`: string |
| `WornOutfit` | `date`: date, `outfitId`: string, `outfit`: `Outfit` |
| `TryOnResult` | `status`: `TryOnStatus`, `imageUri?`: string, `placeholder?`: boolean, `message?`: string |

### Request types

| Type | Fields |
|---|---|
| `UpdateProfileRequest` | `onboarded?`: boolean |
| `StyleRequest` | `prompt`: string (not empty), `lockItemId?`: string, `avoidRecent?`: boolean (default `false`) |
| `RefineRequest` | `instruction`: string (not empty) |
| `ReplacePieceRequest` | `itemId`: string (not empty) |
| `SetSavedRequest` | `saved`: boolean |

## Endpoints

### Context

| Method | Route | Request | Response | Status codes |
|---|---|---|---|---|
| GET | `/api/context` | none | `StyleContext` | 200 |

The date and weekday are real; the weather is a fixed seeded value.

### Profile

| Method | Route | Request | Response | Status codes |
|---|---|---|---|---|
| GET | `/api/profile` | none | `Profile` | 200 |
| PATCH | `/api/profile` | `UpdateProfileRequest` | `Profile` | 200, 400 |
| PUT | `/api/profile/person-photo` | multipart `photo` | `Profile` | 200, 400 |
| DELETE | `/api/profile/person-photo` | none | `Profile` | 200 |

- `PATCH` leaves missing fields unchanged. The app sends `{ "onboarded": true }` to finish setup.
- The person photo is the full-body photo used for try-on.
- `DELETE` clears the photo from the profile but does not delete the file from media storage. It succeeds even if no photo was set.

### Items

| Method | Route | Request | Response | Status codes |
|---|---|---|---|---|
| GET | `/api/items` | none | `Item[]`, newest first | 200 |
| POST | `/api/items` | `NewItem` | `Item` | 201, 400 |
| GET | `/api/items/{id}` | none | `Item` | 200, 404 |
| POST | `/api/items/analyze` | multipart `photo` | `ItemSuggestion` | 200, 400, 502 |

- `POST /api/items` returns a `Location` header pointing to the new item.
- `analyze` stores the photo and tags it, but adds nothing to the closet. The user confirms the suggestion, then the app calls `POST /api/items`.
- The mobile client does not currently use `GET /api/items/{id}`.

### Outfits

| Method | Route | Request | Response | Status codes |
|---|---|---|---|---|
| GET | `/api/outfits/today` | none | `Outfit` | 200, 400, 502 |
| GET | `/api/outfits/saved` | none | `Outfit[]`, newest first | 200 |
| GET | `/api/outfits/{id}` | none | `Outfit` | 200, 404 |
| POST | `/api/outfits/style` | `StyleRequest` | `Outfit` | 201, 400, 404, 502 |
| POST | `/api/outfits/{id}/refine` | `RefineRequest` | `Outfit` (new) | 200, 400, 404, 502 |
| GET | `/api/outfits/{id}/alternatives?slot={slot}` | query `slot`: `Slot`, required | `Item[]` | 200, 400, 404 |
| PUT | `/api/outfits/{id}/pieces/{slot}` | `ReplacePieceRequest` | `Outfit` | 200, 400, 404 |
| POST | `/api/outfits/{id}/reject` | none | `Outfit` (new) | 200, 400, 404, 502 |
| PUT | `/api/outfits/{id}/saved` | `SetSavedRequest` | `Outfit` | 200, 400, 404 |

- **today**: generated on the first call each day, then the same outfit for the rest of that day.
- **style**: uses only items in the closet and returns a `Location` header. `lockItemId` forces one item in; an unknown ID returns 404. `avoidRecent` asks the stylist to avoid pieces worn in the last 7 days; it is a preference, not a guarantee.
- **refine**: applies a free-text change such as "different shoes". The result is a new outfit with a new `id`; the original is unchanged.
- **alternatives**: items in the slot with a formality close to the outfit's. Leaves out the current piece, all watches, and `noRain` items when rain is forecast. May be empty.
- **pieces**: changes the outfit in place and sets `saved` to `false`. Returns 400 if the item belongs to another slot. For `acc`, a watch replaces a watch and any other accessory replaces the first non-watch; if there is none to replace, the item is added.
- **reject**: returns a new outfit for the same prompt. The rejected outfit is kept, and `today` still returns the same outfit as before.
- **Closets that cannot be styled**: `today`, `style`, `refine` and `reject` can return 400 with a `closet` error when the closet is empty or has no top, bottom or shoes. The OpenAPI document does not list this 400 for `today` and `reject`.

### Wears

| Method | Route | Request | Response | Status codes |
|---|---|---|---|---|
| POST | `/api/outfits/{id}/wears` | none | `WearEntry` | 201, 404 |
| GET | `/api/wears` | none | `WornOutfit[]`, newest first | 200 |

- Logging a wear records today's date, adds 1 to `timesWorn` and sets `lastWorn` on every piece.
- There is one entry per day. Logging again on the same day replaces it and takes back the earlier `timesWorn` increments. `lastWorn` is not restored on the replaced outfit's pieces.
- The `Location` header is `/api/wears`.

### Try-on

| Method | Route | Request | Response | Status codes |
|---|---|---|---|---|
| POST | `/api/outfits/{id}/try-on` | none | `TryOnResult` | 200, 404 |

The call is synchronous. Check `status`, because a rendering failure also returns 200:

- `ready`: `imageUri` and `placeholder` are set.
- `needsPhoto`: the profile has no person photo; `message` is set.
- `failed`: rendering failed; `message` is set.

Results are cached per outfit, its pieces and the person photo.

### Demo

| Method | Route | Request | Response | Status codes |
|---|---|---|---|---|
| POST | `/api/demo/reset` | none | none | 204, 404 |

Deletes all data, including the profile, and reloads the demo closet. Uploaded media files are kept. Only available in Development; returns 404 in any other environment.

## Known stubs

- **Weather**: always 57 °F, `"Rain after 4pm"`, `rain: true`.
- **Background removal**: not implemented. `cutoutUri` is the original photo.
- **Try-on**: not implemented. `imageUri` is the person photo itself, with `placeholder: true`.
- **AI without an API key**: outfits come from a rules-based stylist, and `analyze` returns the same fixed suggestion ("New item", a grey tee) for every photo. With a key, both use Claude.

## Backend requirements

- **OpenAPI**: Swagger UI at `/swagger` and the document at `/openapi/v1.json`, in Development only.
- **Database**: `Database:Provider` is `Sqlite` (default) or `SqlServer` (used by `docker-compose.yml`), with the connection string in `ConnectionStrings:Closet`. Migrations and first-run demo seeding happen at startup in Development, or elsewhere when `Database:MigrateOnStartup` is `true`.
- **Media**: files are stored in the folder set by `Media:Folder` (default `media`).
- **Claude**: set `Anthropic:ApiKey` through user-secrets or the `Anthropic__ApiKey` environment variable, never in `appsettings.json`. `Anthropic:Model` selects the model.

## Out of scope for v1

Authentication and multiple users, real weather, push notifications, async try-on with polling, and production hosting.
