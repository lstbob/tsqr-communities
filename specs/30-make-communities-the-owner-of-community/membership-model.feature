Feature: Membership aggregate and outbox
  The membership model, its event times and the outbox are proved by unit and integration tests,
  because the e2e suite cannot read the outbox table or craft tokens.

  @unit @REQ-2
  Scenario: A join writes MemberJoinedCommunity to the outbox in the same commit
    Given an active community
    And a user without a membership in it
    When the user joins the community
    Then one outbox message "MemberJoinedCommunity" carries the user's sub as UserId and the community as CommunityId
    And the message and the membership are saved in one commit

  @unit @REQ-2 @REQ-4
  Scenario: A switch writes MemberJoinedCommunity again
    Given a user with a joined membership in a community
    When the user makes that community active
    Then one more outbox message "MemberJoinedCommunity" is written for that membership

  @unit @REQ-3
  Scenario: A leave writes MemberLeftCommunity
    Given a user with a joined membership in a community
    When the user leaves the community
    Then the membership is left
    And one outbox message "MemberLeftCommunity" is written for that membership

  @unit @REQ-5
  Scenario: Event times of a membership strictly increase even when the clock does not move
    Given a membership that was activated at a time T
    And the clock still shows T
    When the user makes that community active again
    Then the event time is T plus one microsecond

  @unit @REQ-5
  Scenario: Event times are whole microseconds
    Given the clock shows a time with sub-microsecond ticks
    When a user joins an active community
    Then the event time has no sub-microsecond ticks

  @unit @REQ-7
  Scenario: A token without sub cannot change memberships
    Given an active community
    And a caller whose valid token has no sub claim
    When the caller joins the community
    Then the response status is 403
    And no membership and no outbox message is stored

  @unit @REQ-9 @REQ-10 @REQ-11 @REQ-12
  Scenario Outline: A refused command writes nothing
    Given <situation>
    When the user <action>
    Then the result is the error <code>
    And no outbox message is written and nothing is saved

    Examples:
      | situation                                         | action                         | code               |
      | a community that does not exist                   | joins the community            | CommunityNotFound  |
      | a community that is pending confirmation          | joins the community            | CommunityNotActive |
      | a user who is already a member of the community   | joins the community            | AlreadyMember      |
      | a user without a membership in the community      | leaves the community           | MembershipNotFound |
      | a user without a membership in the community      | makes that community active    | MembershipNotFound |

  @unit @REQ-13
  Scenario: Rejoining reuses the existing membership
    Given a user who left a community
    When the user joins the community again
    Then the existing membership is joined again
    And no second membership is added

  @unit @REQ-16
  Scenario: Two concurrent joins of the same membership
    Given an active community
    When the same user sends two joins for it at the same time
    Then one join returns 200
    And the other join returns 409

  @unit @REQ-17
  Scenario: The publisher sends pending messages and marks them processed
    Given two pending outbox messages
    When the outbox publisher runs once
    Then both messages are published with their event names
    And both messages are marked processed

  @unit @REQ-17
  Scenario: A failed publish is marked failed and the batch continues
    Given two pending outbox messages
    And the transport fails for the first message
    When the outbox publisher runs once
    Then the first message is marked failed with the error
    And the second message is published and marked processed
