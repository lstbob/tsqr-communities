Feature: Copy the existing memberships from autheo one time
  Members who joined before the Communities service owned memberships have a row only in autheo.
  The backfill script copies those rows into the Communities memberships.

  Background:
    Given the community "Lozenets Circle" exists in Communities
    And the community "Vitosha Circle" exists in Communities

  @unit @REQ-1 @REQ-2
  Scenario: Active autheo memberships are copied with the join time
    Given autheo has an active membership of user "Ana" in "Lozenets Circle" joined at "2026-03-01T10:00:00Z"
    And Communities has no membership of "Ana"
    When the backfill script runs
    Then Communities has a joined membership of "Ana" in "Lozenets Circle"
    And its JoinedAt is "2026-03-01T10:00:00Z"
    And its ActivatedAt is "2026-03-01T10:00:00Z"

  @unit @REQ-3
  Scenario: A membership that the member left in autheo is not copied
    Given autheo has a membership of user "Boris" in "Lozenets Circle" that was left at "2026-04-01T10:00:00Z"
    When the backfill script runs
    Then Communities has no membership of "Boris" in "Lozenets Circle"

  @unit @REQ-4
  Scenario: A membership of a community that does not exist is skipped
    Given autheo has an active membership of user "Ana" in a community that does not exist in Communities
    And autheo has an active membership of user "Ana" in "Vitosha Circle"
    When the backfill script runs
    Then the script succeeds
    And the script prints that 1 row was skipped
    And Communities has a joined membership of "Ana" in "Vitosha Circle"

  @unit @REQ-5
  Scenario: A membership that a user changed after the move is kept as it is
    Given Communities has a membership of "Ana" in "Lozenets Circle" that was left at "2026-05-01T10:00:00Z"
    And autheo has an active membership of user "Ana" in "Lozenets Circle" joined at "2026-03-01T10:00:00Z"
    When the backfill script runs
    Then the membership of "Ana" in "Lozenets Circle" in Communities is left at "2026-05-01T10:00:00Z"

  @unit @REQ-5
  Scenario: A membership with a later activation is kept as it is
    Given Communities has a joined membership of "Ana" in "Lozenets Circle" activated at "2026-06-01T10:00:00Z"
    And autheo has an active membership of user "Ana" in "Lozenets Circle" joined at "2026-03-01T10:00:00Z"
    When the backfill script runs
    Then the membership of "Ana" in "Lozenets Circle" in Communities is activated at "2026-06-01T10:00:00Z"

  @unit @REQ-6
  Scenario: A second run changes nothing
    Given autheo has an active membership of user "Ana" in "Lozenets Circle" joined at "2026-03-01T10:00:00Z"
    And the backfill script has run once
    When the backfill script runs again
    Then the memberships in Communities are the same as after the first run

  @unit @REQ-7
  Scenario: The script writes no outbox message
    Given autheo has an active membership of user "Ana" in "Lozenets Circle" joined at "2026-03-01T10:00:00Z"
    When the backfill script runs
    Then Communities has the same number of outbox messages as before

  @unit @REQ-8
  Scenario: A member who joined before the move sees the community as active and can leave it
    Given autheo has an active membership of user "Ana" in "Lozenets Circle" joined at "2026-03-01T10:00:00Z"
    And autheo has an active membership of user "Ana" in "Vitosha Circle" joined at "2026-02-01T10:00:00Z"
    When the backfill script runs
    And "Ana" lists their memberships
    Then the list holds "Lozenets Circle" and "Vitosha Circle"
    And only "Lozenets Circle" is marked as active
    When "Ana" leaves "Lozenets Circle"
    Then the leave succeeds

  @unit @REQ-9
  Scenario Outline: The script needs both database URLs
    Given the environment variable <missing> is not set
    When the backfill script runs
    Then the script exits with a non-zero status
    And Communities has no new membership

    Examples:
      | missing                  |
      | AUTHEO_DATABASE_URL      |
      | COMMUNITIES_DATABASE_URL |

  @unit @REQ-10
  Scenario: The README describes the script
    When the README.md of the repository is read
    Then it names "scripts/backfill-memberships.sh"
    And it names "AUTHEO_DATABASE_URL" and "COMMUNITIES_DATABASE_URL"
    And it says when to run the script
    And it shows an example command
