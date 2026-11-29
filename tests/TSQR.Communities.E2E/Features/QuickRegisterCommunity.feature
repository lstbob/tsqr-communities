@e2e
Feature: Quick-register a community
  The admin registers a community and creates the missing city and neighbourhood in the same request.

  @api @REQ-9
  Scenario: The admin quick-registers a community in an existing neighbourhood
    Given the admin created a country with a unique name
    And the admin created a city in that country
    And the admin created a neighbourhood in that city
    And I am signed in as the admin
    When I quick-register a community with a unique name in that neighbourhood
    Then the response status is 200
    And the response JSON has "id"
    When I read that community
    Then the response status is 200
    And the response describes that community
    And the response JSON "statusName" is "PendingConfirmation"

  @api @REQ-10
  Scenario: The admin quick-registers a community in a new city
    Given the admin created a country with a unique name
    And I am signed in as the admin
    When I quick-register a community in a new city of that country
    Then the response status is 200
    When I read that community
    Then the response status is 200
    And the response describes that community
    When I list the cities of that country
    Then the response status is 200
    And the response lists the registered city

  @api @REQ-11
  Scenario: A quick-register request without a neighbourhood name is rejected
    Given the admin created a country with a unique name
    And the admin created a city in that country
    And I am signed in as the admin
    When I quick-register a community with an empty neighbourhood name
    Then the response status is 400
    And the response JSON "code" is "QuickRegisterFailed"

  @api @REQ-12
  Scenario: A quick-register request with an existing community name is rejected
    Given the admin created a country with a unique name
    And the admin created a city in that country
    And the admin created a neighbourhood in that city
    And the admin quick-registered a community in that neighbourhood
    And I am signed in as the admin
    When I quick-register a community with the same name
    Then the response status is 400
    And the response JSON "code" is "QuickRegisterFailed"

  @api @REQ-13
  Scenario: A caller who is not signed in cannot quick-register a community
    Given the admin created a country with a unique name
    And the admin created a city in that country
    And the admin created a neighbourhood in that city
    And I am not signed in
    When I quick-register a community with a unique name in that neighbourhood
    Then the response status is 401
