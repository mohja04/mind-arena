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

void ASyndicatePlayerController::SubmitNightAction(ASyndicatePlayerState* Target)
{
    ServerSubmitNightAction(Target);
}

void ASyndicatePlayerController::ServerSubmitNightAction_Implementation(ASyndicatePlayerState* Target)
{
    ASyndicateGameMode* GM = GetWorld() ? GetWorld()->GetAuthGameMode<ASyndicateGameMode>() : nullptr;
    ASyndicatePlayerState* Actor = GetPlayerState<ASyndicatePlayerState>();
    if (GM && Actor)
    {
        GM->SubmitNightAction(Actor, Target);
    }
}

void ASyndicatePlayerController::ClientReceiveInvestigationResult_Implementation(bool bTargetIsMafia)
{
    // Present the result only to this Detective's owning client.
    // Bind this event to a private localized UMG notification.
}
