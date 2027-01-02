#include "SyndicateGameMode.h"
#include "Engine/World.h"
#include "TimerManager.h"

ASyndicateGameMode::ASyndicateGameMode()
{
    bUseSeamlessTravel = true;
}

void ASyndicateGameMode::BeginPlay()
{
    Super::BeginPlay();
}

bool ASyndicateGameMode::CanStartMatch(int32 ConnectedPlayers) const
{
    return HasAuthority()
        && ConnectedPlayers >= SyndicateRules::MinPlayers
        && ConnectedPlayers <= SyndicateRules::MaxPlayers;
}

void ASyndicateGameMode::StartSpeakingTurn(int32 SpeakingPlayerSeat)
{
    if (!HasAuthority() || !GetWorld())
    {
        return;
    }

    CurrentSpeakingSeat = SpeakingPlayerSeat;
    SpeakingTimeRemaining = SyndicateRules::SpeakingDurationSeconds;
    GetWorldTimerManager().ClearTimer(SpeakingTimerHandle);
    GetWorldTimerManager().SetTimer(
        SpeakingTimerHandle,
        this,
        &ASyndicateGameMode::TickSpeakingTimer,
        1.0f,
        true
    );
    OnSpeakingTurnChanged(CurrentSpeakingSeat, SpeakingTimeRemaining);
}

void ASyndicateGameMode::TickSpeakingTimer()
{
    if (!HasAuthority())
    {
        return;
    }

    SpeakingTimeRemaining = FMath::Max(0.0f, SpeakingTimeRemaining - 1.0f);
    OnSpeakingTurnChanged(CurrentSpeakingSeat, SpeakingTimeRemaining);

    if (SpeakingTimeRemaining <= 0.0f)
    {
        EndSpeakingTurn();
    }
}

void ASyndicateGameMode::EndSpeakingTurn()
{
    if (GetWorld())
    {
        GetWorldTimerManager().ClearTimer(SpeakingTimerHandle);
    }

    CurrentSpeakingSeat = INDEX_NONE;
    SpeakingTimeRemaining = SyndicateRules::SpeakingDurationSeconds;
    // Blueprint/server flow advances to the next eligible living player.
}bool ASyndicateGameMode::SubmitVote(ASyndicatePlayerState* Voter, ASyndicatePlayerState* Target)
{
    if (!HasAuthority() || !Voter || !Target || !Voter->bAlive || !Target->bAlive || Voter == Target)
    {
        return false;
    }

    if (ASyndicateGameState* GS = GetGameState<ASyndicateGameState>())
    {
        if (GS->Phase != ESyndicateRoundPhase::Voting)
        {
            return false;
        }
    }
    else
    {
        return false;
    }

    Votes.Add(Voter, Target);
    if (ASyndicateGameState* GS = GetGameState<ASyndicateGameState>())
    {
        GS->VotesCast = Votes.Num();
        GS->ForceNetUpdate();
    }
    return true;
}

