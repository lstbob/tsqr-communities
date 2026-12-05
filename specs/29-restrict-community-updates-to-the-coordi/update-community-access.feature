Feature: Restrict community updates to the coordinators of that community
  A coordinator changes only the community of the community_id claim. A platform admin changes any community.

  @unit @REQ-5
  Scenario: A caller of another community is refused and nothing is saved
    Given community 2 exists
    And the caller is not a platform admin and has the community_id 1
    When the caller updates community 2
    Then the update fails with the error code "Forbidden"
    And the community is not saved

  @unit @REQ-5
  Scenario: A caller with no community_id is refused and nothing is saved
    Given community 2 exists
    And the caller is not a platform admin and has no community_id
    When the caller updates community 2
    Then the update fails with the error code "Forbidden"
    And the community is not saved

  @unit @REQ-3
  Scenario: A coordinator of the community updates it
    Given community 2 exists
    And the caller is not a platform admin and has the community_id 2
    When the caller updates community 2
    Then the update succeeds
    And the community is saved once

  @unit @REQ-4
  Scenario: A platform admin updates any community
    Given community 2 exists
    And the caller is a platform admin and has no community_id
    When the caller updates community 2
    Then the update succeeds
    And the community is saved once

  @api @REQ-1
  Scenario: A coordinator of community A cannot update community B
    Given a community A and a community B exist
    And I hold a token with communities.manage and the community_id of community A
    When I send a PUT request to "/api/communities" for community B
    Then the response status is 403
    And community B is unchanged

  @api @REQ-2
  Scenario: A token with no community_id cannot update a community
    Given a community exists
    And I hold a token with only communities.manage
    When I send a PUT request to "/api/communities" for that community
    Then the response status is 403

  @api @REQ-2
  Scenario: A token with a non-numeric community_id cannot update a community
    Given a community exists
    And I hold a token with communities.manage and the community_id "abc"
    When I send a PUT request to "/api/communities" for that community
    Then the response status is 403

  @api @REQ-3
  Scenario: A coordinator of community A updates community A
    Given a community A exists
    And I hold a token with communities.manage and the community_id of community A
    When I send a PUT request to "/api/communities" for community A
    Then the response status is 200

  @api @REQ-4
  Scenario: An admin token updates any community
    Given a community exists
    And I hold a token with geography.manage and communities.manage
    When I send a PUT request to "/api/communities" for that community
    Then the response status is 200

  @api @REQ-6
  Scenario: A request without a token is refused
    Given a community exists
    And I am not signed in
    When I send a PUT request to "/api/communities" for that community
    Then the response status is 401
