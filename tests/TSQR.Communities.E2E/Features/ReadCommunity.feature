@e2e
Feature: Read a community
  A visitor reads one community and lists the communities of a country.

  @api @REQ-6
  Scenario: A visitor reads one community
    Given the admin created a country with a unique name
    And the admin created a city in that country
    And the admin created a neighbourhood in that city
    And the admin quick-registered a community in that neighbourhood
    And I am not signed in
    When I read that community
    Then the response status is 200
    And the response describes that community
    And the response JSON "statusName" is "PendingConfirmation"

  @api @REQ-7
  Scenario: A community that does not exist is not found
    Given I am not signed in
    When I send a GET request to "/api/communities/2147483000"
    Then the response status is 404

  @api @REQ-8
  Scenario: A visitor lists the communities of a country
    Given the admin created a country with a unique name
    And the admin created a city in that country
    And the admin created a neighbourhood in that city
    And the admin quick-registered a community in that neighbourhood
    And I am not signed in
    When I list the communities of that country
    Then the response status is 200
    And the response lists that community
    And the response JSON "totalCount" is "1"
