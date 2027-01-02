#include "SyndicatePlayerState.h"
#include "Net/UnrealNetwork.h"

ASyndicatePlayerState::ASyndicatePlayerState()
{
    bReplicates = true;
}

void ASyndicatePlayerState::OnRep_Role()
{
    // Blueprint UI listens for role changes; role data is owner-only replicated.
}

void ASyndicatePlayerState::SetRoleOnServer(ESyndicateRole NewRole)
{
    if (HasAuthority())
    {
        Role = NewRole;
        ForceNetUpdate();
    }
}

void ASyndicatePlayerState::GetLifetimeReplicatedProps(TArray<FLifetimeProperty>& OutLifetimeProps) const
{
    Super::GetLifetimeReplicatedProps(OutLifetimeProps);
    DOREPLIFETIME_CONDITION(ASyndicatePlayerState, Role, COND_OwnerOnly);
    DOREPLIFETIME(ASyndicatePlayerState, bAlive);
    DOREPLIFETIME(ASyndicatePlayerState, SeatIndex);
}
