@e2e
Feature: Update a community
  Only a platform admin, or a coordinator of that community, can update a community.

  @api @REQ-4
  Scenario: The admin updates any community
    Given the admin created a country with a unique name
    And the admin created a city in that country
    And the admin created a neighbourhood in that city
    And the admin quick-registered a community in that neighbourhood
    And I am signed in as the admin
    When I update that community with the description "Updated by the admin."
    Then the response status is 200
    When I read that community
    Then the response status is 200
    And the response JSON "description" is "Updated by the admin."

  @api @REQ-6
  Scenario: A visitor without a token cannot update a community
    Given the admin created a country with a unique name
    And the admin created a city in that country
    And the admin created a neighbourhood in that city
    And the admin quick-registered a community in that neighbourhood
    And I am not signed in
    When I update that community with the description "Changed by a visitor."
    Then the response status is 401
