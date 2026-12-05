# Requirements

- REQ-1 (unwanted): If a caller is not a platform admin and the community_id claim of the caller differs from the id of the community to update, then the Communities service shall respond to PUT /api/communities with status 403 and leave the community unchanged.
- REQ-2 (unwanted): If a caller is not a platform admin and the token has no valid numeric community_id claim, then the Communities service shall respond to PUT /api/communities with status 403.
- REQ-3 (event): When a caller with the communities.manage permission and a community_id claim equal to the id of the community sends PUT /api/communities, the Communities service shall update that community and respond with status 200.
- REQ-4 (event): When a platform admin sends PUT /api/communities for any community, the Communities service shall update that community and respond with status 200.
- REQ-5 (unwanted): If the caller may not manage the target community, then the Communities service shall return a Forbidden error from the update use case without loading or saving the community.
- REQ-6 (unwanted): If a PUT /api/communities request has no access token, then the Communities service shall respond with status 401.
