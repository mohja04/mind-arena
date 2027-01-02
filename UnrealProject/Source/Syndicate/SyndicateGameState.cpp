#include "SyndicateGameState.h"
#include "Net/UnrealNetwork.h"

void ASyndicateGameState::GetLifetimeReplicatedProps(TArray<FLifetimeProperty>& OutLifetimeProps) const
{
    Super::GetLifetimeReplicatedProps(OutLifetimeProps);
    DOREPLIFETIME(ASyndicateGameState, Phase);
    DOREPLIFETIME(ASyndicateGameState, RoundNumber);
    DOREPLIFETIME(ASyndicateGameState, CurrentSpeakingSeat);
    DOREPLIFETIME(ASyndicateGameState, SpeakingSecondsRemaining);
    DOREPLIFETIME(ASyndicateGameState, ConnectedPlayers);
    DOREPLIFETIME(ASyndicateGameState, VotesCast);
}
