@e2e
Feature: Communities service health
  The gateway routes the health check to the Communities API.

  @api @REQ-1
  Scenario: The Communities API is healthy
    When I send a GET request to "/api/health"
    Then the response status is 200
