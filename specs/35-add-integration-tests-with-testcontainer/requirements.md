# Requirements

- REQ-1 (ubiquitous): The integration test suite shall run the communities WebApi in memory against a PostgreSQL 16 container that has the communities init scripts applied.
- REQ-2 (event): When a caller with the geography.manage permission creates a country, a city, a neighbourhood or a community, the integration test suite shall read the stored row back through a paginated query.
- REQ-3 (unwanted): If a community row changes after the handler reads it, then the integration test suite shall make sure that the update returns HTTP 409.
- REQ-4 (unwanted): If a caller has a valid token without the permission that an endpoint needs, then the integration test suite shall make sure that the endpoint returns HTTP 403.
- REQ-5 (unwanted): If a caller sends a write request without a valid token, then the integration test suite shall make sure that the endpoint returns HTTP 401.
- REQ-6 (ubiquitous): The integration test suite shall have a fully qualified name that contains Integration, so that the unit filter FullyQualifiedName!~Integration skips it.
