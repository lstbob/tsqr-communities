@e2e
Feature: Browse the geography
  A visitor browses the countries, the cities and the neighbourhoods of the communities map.

  @api @REQ-2
  Scenario: The country list includes a country that exists
    Given the admin created a country with a unique name
    And I am not signed in
    When I list the countries
    Then the response status is 200
    And the response lists that country

  @api @REQ-3
  Scenario: The city list shows only the cities of one country
    Given the admin created a country with a unique name
    And the admin created a city in that country
    And I am not signed in
    When I list the cities of that country
    Then the response status is 200
    And the response lists that city
    And the response JSON "totalCount" is "1"

  @api @REQ-4
  Scenario: The neighbourhood list shows only the neighbourhoods of one city
    Given the admin created a country with a unique name
    And the admin created a city in that country
    And the admin created a neighbourhood in that city
    And I am not signed in
    When I list the neighbourhoods of that city
    Then the response status is 200
    And the response lists that neighbourhood
    And the response JSON "totalCount" is "1"

  @api @REQ-5
  Scenario: The second page of the city list has one item
    Given the admin created a country with a unique name
    And the admin created a city in that country
    And the admin created a city in that country
    And I am not signed in
    When I list the cities of that country with page 2 and page size 1
    Then the response status is 200
    And the response JSON "items" has 1 items
    And the response JSON "totalCount" is "2"
    And the response JSON "page" is "2"
    And the response JSON "pageSize" is "1"
