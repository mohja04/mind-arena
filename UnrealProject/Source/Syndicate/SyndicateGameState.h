#pragma once

#include "CoreMinimal.h"
#include "GameFramework/GameStateBase.h"
#include "SyndicateTypes.h"
#include "SyndicateGameState.generated.h"

UCLASS()
class SYNDICATE_API ASyndicateGameState : public AGameStateBase
{
    GENERATED_BODY()

public:
    UPROPERTY(Replicated, BlueprintReadOnly, Category="Syndicate|Match")
    ESyndicateRoundPhase Phase = ESyndicateRoundPhase::WaitingForPlayers;

    UPROPERTY(Replicated, BlueprintReadOnly, Category="Syndicate|Match")
    int32 RoundNumber = 0;

    UPROPERTY(Replicated, BlueprintReadOnly, Category="Syndicate|Match")
    int32 CurrentSpeakingSeat = INDEX_NONE;

    UPROPERTY(Replicated, BlueprintReadOnly, Category="Syndicate|Match")
    float SpeakingSecondsRemaining = 0.0f;

    UPROPERTY(Replicated, BlueprintReadOnly, Category="Syndicate|Match")
    int32 ConnectedPlayers = 0;

    UPROPERTY(Replicated, BlueprintReadOnly, Category="Syndicate|Voting")
    int32 VotesCast = 0;

    virtual void GetLifetimeReplicatedProps(TArray<FLifetimeProperty>& OutLifetimeProps) const override;
};
