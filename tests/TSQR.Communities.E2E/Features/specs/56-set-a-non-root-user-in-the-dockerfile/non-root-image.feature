Feature: Communities image runs as a non-root user
  The runtime stage of the Dockerfile sets a numeric non-root user.
  The image does not depend on the compose stack for this.

  @unit @REQ-1
  Scenario: The runtime stage sets a non-root user before the entrypoint
    Given the Dockerfile of the Communities image
    When I read its runtime stage
    Then the stage sets the user to "$APP_UID" before the entrypoint
    And the stage never sets the user to root or to 0

  @api @REQ-2
  Scenario: The image answers on its health endpoint when it starts alone
    Given the Communities image started with plain docker run and no user option
    When I send a GET request to "/api/health"
    Then the response status is 200

  @api @REQ-3
  Scenario: The Communities API is healthy through the gateway
    Given the stack runs the Communities image
    When I send a GET request to "/api/health"
    Then the response status is 200
