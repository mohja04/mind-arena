#pragma once

#include "CoreMinimal.h"
#include "GameFramework/PlayerState.h"
#include "SyndicateTypes.h"
#include "SyndicatePlayerState.generated.h"

UCLASS()
class SYNDICATE_API ASyndicatePlayerState : public APlayerState
{
    GENERATED_BODY()

public:
    ASyndicatePlayerState();

    UPROPERTY(ReplicatedUsing=OnRep_Role, BlueprintReadOnly, Category="Syndicate|Role")
    ESyndicateRole Role = ESyndicateRole::Unassigned;

    UPROPERTY(Replicated, BlueprintReadOnly, Category="Syndicate|Player")
    bool bAlive = true;

    UPROPERTY(Replicated, BlueprintReadOnly, Category="Syndicate|Player")
    int32 SeatIndex = INDEX_NONE;

    UFUNCTION()
    void OnRep_Role();

    void SetRoleOnServer(ESyndicateRole NewRole);

    virtual void GetLifetimeReplicatedProps(TArray<FLifetimeProperty>& OutLifetimeProps) const override;
};
