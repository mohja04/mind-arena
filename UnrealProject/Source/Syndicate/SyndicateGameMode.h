#pragma once

#include "CoreMinimal.h"
#include "GameFramework/GameModeBase.h"
#include "SyndicateTypes.h"
#include "SyndicateGameMode.generated.h"

UCLASS()
class SYNDICATE_API ASyndicateGameMode : public AGameModeBase
{
    GENERATED_BODY()

public:
    ASyndicateGameMode();

    UFUNCTION(BlueprintCallable, Category="Syndicate|Match")
    bool CanStartMatch(int32 ConnectedPlayers) const;

    UFUNCTION(BlueprintCallable, Category="Syndicate|Match")
    void StartSpeakingTurn(int32 SpeakingPlayerSeat);

    UFUNCTION(BlueprintCallable, Category="Syndicate|Match")
    void EndSpeakingTurn();

    UFUNCTION(BlueprintImplementableEvent, Category="Syndicate|Match")
    void OnSpeakingTurnChanged(int32 PlayerSeat, float RemainingSeconds);

protected:
    virtual void BeginPlay() override;

private:
    FTimerHandle SpeakingTimerHandle;
    int32 CurrentSpeakingSeat = INDEX_NONE;
    float SpeakingTimeRemaining = SyndicateRules::SpeakingDurationSeconds;

    void TickSpeakingTimer();
};
