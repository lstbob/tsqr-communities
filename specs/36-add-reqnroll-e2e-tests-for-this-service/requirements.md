# Requirements

- REQ-1 (event): When a caller sends GET /api/health through the gateway, the Communities API shall respond with status 200.
- REQ-2 (event): When a caller who is not signed in lists the countries, the Communities API shall return a page that includes each country that exists.
- REQ-3 (event): When a caller who is not signed in lists the cities with a country id, the Communities API shall return only the cities of that country.
- REQ-4 (event): When a caller who is not signed in lists the neighbourhoods with a city id, the Communities API shall return only the neighbourhoods of that city.
- REQ-5 (event): When a caller requests page 2 with a page size of 1 for a country that has 2 cities, the Communities API shall return 1 item and a total count of 2.
- REQ-6 (event): When a caller who is not signed in reads a community by its id, the Communities API shall return the name, slug, description, status, neighbourhood, city and country of that community.
- REQ-7 (unwanted): If the id of a community does not exist, then the Communities API shall respond with status 404.
- REQ-8 (event): When a caller who is not signed in lists the communities with a country name, the Communities API shall return the communities of that country.
- REQ-9 (event): When the admin quick-registers a community in an existing neighbourhood, the Communities API shall return the id of a new community with the status PendingConfirmation.
- REQ-10 (event): When the admin quick-registers a community with a city and a neighbourhood that do not exist, the Communities API shall create the city and the neighbourhood in the existing country.
- REQ-11 (unwanted): If the neighbourhood name of a quick-register request is empty, then the Communities API shall respond with status 400 and the error code QuickRegisterFailed.
- REQ-12 (unwanted): If a community with the same slug exists, then the Communities API shall respond to a quick-register request with status 400 and the error code QuickRegisterFailed.
- REQ-13 (unwanted): If the caller is not signed in, then the Communities API shall respond to a quick-register request with status 401.
