#pragma once

#include "CoreMinimal.h"
#include "GameFramework/GameModeBase.h"
#include "SyndicateTypes.h"
#include "SyndicateGameMode.generated.h"

class ASyndicatePlayerState;

UCLASS()
class SYNDICATE_API ASyndicateGameMode : public AGameModeBase
{
    GENERATED_BODY()

public:
    ASyndicateGameMode();

    virtual void PostLogin(APlayerController* NewPlayer) override;
    virtual void Logout(AController* Exiting) override;

    UFUNCTION(BlueprintCallable, Category="Syndicate|Match")
    bool CanStartMatch(int32 ConnectedPlayers) const;

    UFUNCTION(BlueprintCallable, Category="Syndicate|Match")
    bool StartMatchWithCurrentPlayers();

    UFUNCTION(BlueprintCallable, Category="Syndicate|Match")
    void BeginNightPhase();

    UFUNCTION(BlueprintCallable, Category="Syndicate|Match")
    void BeginDayDiscussion();

    UFUNCTION(BlueprintCallable, Category="Syndicate|Match")
    void StartSpeakingTurn(int32 SpeakingPlayerSeat);

    UFUNCTION(BlueprintCallable, Category="Syndicate|Match")
    void EndSpeakingTurn();

    bool SubmitVote(ASyndicatePlayerState* Voter, ASyndicatePlayerState* Target);
    bool SubmitNightAction(ASyndicatePlayerState* Actor, ASyndicatePlayerState* Target);

    UFUNCTION(BlueprintCallable, Category="Syndicate|Voting")
    bool BeginVoting();

    UFUNCTION(BlueprintCallable, Category="Syndicate|Voting")
    void ResolveVoting();

    UFUNCTION(BlueprintCallable, Category="Syndicate|Night")
    void ResolveNight();

    UFUNCTION(BlueprintImplementableEvent, Category="Syndicate|Match")
    void OnSpeakingTurnChanged(int32 PlayerSeat, float RemainingSeconds);

    UFUNCTION(BlueprintImplementableEvent, Category="Syndicate|Voting")
    void OnVotingResolved(ASyndicatePlayerState* EliminatedPlayer, bool bWasTie);

    UFUNCTION(BlueprintImplementableEvent, Category="Syndicate|Night")
    void OnNightResolved(ASyndicatePlayerState* EliminatedPlayer);

protected:
    virtual void BeginPlay() override;

private:
    FTimerHandle SpeakingTimerHandle;
    int32 CurrentSpeakingSeat = INDEX_NONE;
    float SpeakingTimeRemaining = SyndicateRules::SpeakingDurationSeconds;
    TMap<ASyndicatePlayerState*, ASyndicatePlayerState*> Votes;
    TMap<ASyndicatePlayerState*, ASyndicatePlayerState*> NightActions;

    void TickSpeakingTimer();
    bool AssignRoles(const TArray<ASyndicatePlayerState*>& Players);
    void UpdateWinState();
    void RefreshLobbyPlayerCount();
};
