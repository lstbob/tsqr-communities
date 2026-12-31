@e2e
Feature: Community membership
  Communities owns which user belongs to which community.
  A signed-in user joins, leaves and switches the active community of their own account,
  and autheo puts the active community in the community_id claim of the next token.

  Background:
    Given the admin created a country with a unique name
    And the admin created a city in that country
    And the admin created a neighbourhood in that city

  @api @REQ-1 @REQ-14
  Scenario: A user joins an active community and it becomes active
    Given the admin quick-registered a community in that neighbourhood
    And the admin confirmed that community
    And I am signed in as a user without a community
    When I join that community
    Then the response status is 200
    And the response JSON "isActive" is "true"
    When I list my memberships
    Then the response status is 200
    And my memberships list that community as the only active one

  @api @REQ-18
  Scenario: A new member receives community_id in the next sign-in token
    Given the admin quick-registered a community in that neighbourhood
    And the admin confirmed that community
    And I am signed in as a user without a community
    When I join that community
    Then the response status is 200
    And my next sign-in token carries that community as community_id

  @api @REQ-4 @REQ-14
  Scenario: A member switches the active community
    Given the admin quick-registered community "A" in that neighbourhood and confirmed it
    And the admin quick-registered community "B" in that neighbourhood and confirmed it
    And I am signed in as a user without a community
    And I joined community "A"
    And I joined community "B"
    When I switch my active community to "A"
    Then the response status is 200
    When I list my memberships
    Then my memberships list community "A" as the only active one
    And my memberships list community "B" as not active

  @api @REQ-19
  Scenario: A switch of the active community reaches the sign-in token
    Given the admin quick-registered community "A" in that neighbourhood and confirmed it
    And the admin quick-registered community "B" in that neighbourhood and confirmed it
    And I am signed in as a user without a community
    And I joined community "A"
    And I joined community "B"
    And my next sign-in token carries community "B" as community_id
    When I switch my active community to "A"
    Then the response status is 200
    And my next sign-in token carries community "A" as community_id

  @api @REQ-3 @REQ-15
  Scenario: Leaving the active community makes the previous membership active
    Given the admin quick-registered community "A" in that neighbourhood and confirmed it
    And the admin quick-registered community "B" in that neighbourhood and confirmed it
    And I am signed in as a user without a community
    And I joined community "A"
    And I joined community "B"
    When I leave community "B"
    Then the response status is 204
    When I list my memberships
    Then my memberships do not list community "B"
    And my memberships list community "A" as the only active one

  @api @REQ-13
  Scenario: A user who left a community can join it again
    Given the admin quick-registered a community in that neighbourhood
    And the admin confirmed that community
    And I am signed in as a user without a community
    And I joined that community
    And I left that community
    When I join that community
    Then the response status is 200
    When I list my memberships
    Then my memberships list that community as the only active one

  @api @REQ-6
  Scenario: A user id in the request body is ignored
    Given the admin quick-registered a community in that neighbourhood
    And the admin confirmed that community
    And I am signed in as a user without a community
    When I join that community with a body that names another user
    Then the response status is 200
    When I list my memberships
    Then my memberships list that community as the only active one

  @api @REQ-8
  Scenario: A visitor without a token cannot join a community
    Given the admin quick-registered a community in that neighbourhood
    And the admin confirmed that community
    And I am not signed in
    When I join that community
    Then the response status is 401

  @api @REQ-9
  Scenario: Joining a community that does not exist is refused
    Given I am signed in as a user without a community
    When I join the community with id 2147483000
    Then the response status is 404
    And the response JSON "code" is "CommunityNotFound"

  @api @REQ-10
  Scenario: Joining a community that is not confirmed is refused
    Given the admin quick-registered a community in that neighbourhood
    And I am signed in as a user without a community
    When I join that community
    Then the response status is 400
    And the response JSON "code" is "CommunityNotActive"

  @api @REQ-11
  Scenario: Joining the same community twice is refused
    Given the admin quick-registered a community in that neighbourhood
    And the admin confirmed that community
    And I am signed in as a user without a community
    And I joined that community
    When I join that community
    Then the response status is 409
    And the response JSON "code" is "AlreadyMember"

  @api @REQ-12
  Scenario: Leaving a community without a membership is refused
    Given the admin quick-registered a community in that neighbourhood
    And the admin confirmed that community
    And I am signed in as a user without a community
    When I leave that community
    Then the response status is 404
    And the response JSON "code" is "MembershipNotFound"

  @api @REQ-12
  Scenario: Switching to a community without a membership is refused
    Given the admin quick-registered a community in that neighbourhood
    And the admin confirmed that community
    And I am signed in as a user without a community
    When I switch my active community to that community
    Then the response status is 404
    And the response JSON "code" is "MembershipNotFound"
