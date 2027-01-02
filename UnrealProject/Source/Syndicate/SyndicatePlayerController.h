#pragma once

#include "CoreMinimal.h"
#include "GameFramework/PlayerController.h"
#include "SyndicatePlayerController.generated.h"

class ASyndicatePlayerState;

UCLASS()
class SYNDICATE_API ASyndicatePlayerController : public APlayerController
{
    GENERATED_BODY()

public:
    UFUNCTION(BlueprintCallable, Category="Syndicate|Voting")
    void CastVote(ASyndicatePlayerState* Target);

    UFUNCTION(Server, Reliable)
    void ServerCastVote(ASyndicatePlayerState* Target);

    UFUNCTION(BlueprintCallable, Category="Syndicate|Night")
    void SubmitNightAction(ASyndicatePlayerState* Target);

    UFUNCTION(Server, Reliable)
    void ServerSubmitNightAction(ASyndicatePlayerState* Target);

    UFUNCTION(Client, Reliable)
    void ClientReceiveInvestigationResult(bool bTargetIsMafia);
};
