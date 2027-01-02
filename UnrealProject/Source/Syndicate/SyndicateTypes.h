#pragma once

#include "CoreMinimal.h"
#include "SyndicateTypes.generated.h"

UENUM(BlueprintType)
enum class ESyndicateRole : uint8
{
    Unassigned UMETA(DisplayName="Unassigned"),
    Citizen UMETA(DisplayName="Citizen"),
    Mafia UMETA(DisplayName="Mafia"),
    Godfather UMETA(DisplayName="Godfather"),
    Detective UMETA(DisplayName="Detective"),
    Doctor UMETA(DisplayName="Doctor")
};

UENUM(BlueprintType)
enum class ESyndicateRoundPhase : uint8
{
    WaitingForPlayers,
    RoleReveal,
    Night,
    DayDiscussion,
    Voting,
    RoundResolution,
    MatchFinished
};

UENUM(BlueprintType)
enum class ESyndicateLanguage : uint8
{
    English,
    Arabic
};

USTRUCT(BlueprintType)
struct FSyndicatePlayerSlot
{
    GENERATED_BODY()

    UPROPERTY(BlueprintReadOnly)
    int32 SeatIndex = INDEX_NONE;

    UPROPERTY(BlueprintReadOnly)
    FString PublicPlayerId;

    UPROPERTY(BlueprintReadOnly)
    bool bIsConnected = false;

    UPROPERTY(BlueprintReadOnly)
    bool bIsAlive = true;
};

namespace SyndicateRules
{
    constexpr int32 MinPlayers = 7;
    constexpr int32 MaxPlayers = 16;
    constexpr float SpeakingDurationSeconds = 60.0f;
}
