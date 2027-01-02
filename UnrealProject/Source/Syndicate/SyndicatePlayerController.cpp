#include "SyndicatePlayerController.h"
#include "SyndicateGameMode.h"
#include "SyndicatePlayerState.h"

void ASyndicatePlayerController::CastVote(ASyndicatePlayerState* Target)
{
    ServerCastVote(Target);
}

void ASyndicatePlayerController::ServerCastVote_Implementation(ASyndicatePlayerState* Target)
{
    ASyndicateGameMode* GM = GetWorld() ? GetWorld()->GetAuthGameMode<ASyndicateGameMode>() : nullptr;
    ASyndicatePlayerState* Voter = GetPlayerState<ASyndicatePlayerState>();
    if (GM && Voter)
    {
        GM->SubmitVote(Voter, Target);
    }
}
