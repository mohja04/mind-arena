#include "SyndicateGameMode.h"
#include "SyndicateGameState.h"
#include "SyndicatePlayerState.h"
#include "SyndicatePlayerController.h"
#include "Engine/World.h"
#include "TimerManager.h"

ASyndicateGameMode::ASyndicateGameMode()
{
    bUseSeamlessTravel = true;
    GameStateClass = ASyndicateGameState::StaticClass();
    PlayerStateClass = ASyndicatePlayerState::StaticClass();
    PlayerControllerClass = ASyndicatePlayerController::StaticClass();
}

void ASyndicateGameMode::BeginPlay()
{
    Super::BeginPlay();
    RefreshLobbyPlayerCount();
}

void ASyndicateGameMode::PostLogin(APlayerController* NewPlayer)
{
    Super::PostLogin(NewPlayer);
    if (!HasAuthority() || !NewPlayer) return;

    TArray<bool> Occupied;
    Occupied.Init(false, SyndicateRules::MaxPlayers);
    for (APlayerState* BaseState : GameState->PlayerArray)
    {
        if (ASyndicatePlayerState* State = Cast<ASyndicatePlayerState>(BaseState))
        {
            if (State != NewPlayer->PlayerState && Occupied.IsValidIndex(State->SeatIndex))
                Occupied[State->SeatIndex] = true;
        }
    }

    int32 FreeSeat = INDEX_NONE;
    for (int32 Seat = 0; Seat < Occupied.Num(); ++Seat)
    {
        if (!Occupied[Seat]) { FreeSeat = Seat; break; }
    }

    if (FreeSeat == INDEX_NONE)
    {
        NewPlayer->ClientReturnToMainMenuWithTextReason(
            FText::FromString(TEXT("This room is full. Maximum 16 players.")));
        return;
    }

    if (ASyndicatePlayerState* State = NewPlayer->GetPlayerState<ASyndicatePlayerState>())
    {
        State->SeatIndex = FreeSeat;
        State->bAlive = true;
        State->ForceNetUpdate();
    }
    RefreshLobbyPlayerCount();
}

void ASyndicateGameMode::Logout(AController* Exiting)
{
    Super::Logout(Exiting);
    RefreshLobbyPlayerCount();
}

void ASyndicateGameMode::RefreshLobbyPlayerCount()
{
    if (ASyndicateGameState* GS = GetGameState<ASyndicateGameState>())
    {
        GS->ConnectedPlayers = GameState ? GameState->PlayerArray.Num() : 0;
        GS->ForceNetUpdate();
    }
}

bool ASyndicateGameMode::CanStartMatch(int32 ConnectedPlayers) const
{
    return HasAuthority() && ConnectedPlayers >= SyndicateRules::MinPlayers
        && ConnectedPlayers <= SyndicateRules::MaxPlayers;
}

bool ASyndicateGameMode::StartMatchWithCurrentPlayers()
{
    if (!HasAuthority()) return false;
    TArray<ASyndicatePlayerState*> Players;
    for (APlayerState* BaseState : GameState->PlayerArray)
    {
        if (ASyndicatePlayerState* Player = Cast<ASyndicatePlayerState>(BaseState))
            if (Player->GetPlayerController()) Players.Add(Player);
    }
    if (!CanStartMatch(Players.Num()) || !AssignRoles(Players)) return false;

    Votes.Reset();
    NightActions.Reset();
    if (ASyndicateGameState* GS = GetGameState<ASyndicateGameState>())
    {
        GS->RoundNumber = 1;
        GS->Phase = ESyndicateRoundPhase::RoleReveal;
        GS->VotesCast = 0;
        GS->ForceNetUpdate();
    }
    return true;
}

bool ASyndicateGameMode::AssignRoles(const TArray<ASyndicatePlayerState*>& Players)
{
    if (!HasAuthority() || Players.Num() < SyndicateRules::MinPlayers ||
        Players.Num() > SyndicateRules::MaxPlayers) return false;

    TArray<ASyndicatePlayerState*> Shuffled = Players;
    for (int32 Index = Shuffled.Num() - 1; Index > 0; --Index)
        Shuffled.Swap(Index, FMath::RandRange(0, Index));

    TArray<ESyndicateRole> Roles;
    const int32 MafiaTeamSize = FMath::Max(2, FMath::CeilToInt(Players.Num() / 4.0f));
    Roles.Add(ESyndicateRole::Godfather);
    for (int32 Index = 1; Index < MafiaTeamSize; ++Index) Roles.Add(ESyndicateRole::Mafia);
    Roles.Add(ESyndicateRole::Detective);
    Roles.Add(ESyndicateRole::Doctor);
    while (Roles.Num() < Players.Num()) Roles.Add(ESyndicateRole::Citizen);

    for (int32 Index = 0; Index < Shuffled.Num(); ++Index)
    {
        Shuffled[Index]->bAlive = true;
        Shuffled[Index]->SeatIndex = Index;
        Shuffled[Index]->SetRoleOnServer(Roles[Index]);
    }
    return true;
}

void ASyndicateGameMode::BeginNightPhase()
{
    if (!HasAuthority()) return;
    NightActions.Reset();
    if (ASyndicateGameState* GS = GetGameState<ASyndicateGameState>())
    {
        GS->Phase = ESyndicateRoundPhase::Night;
        GS->ForceNetUpdate();
    }
}

void ASyndicateGameMode::BeginDayDiscussion()
{
    if (!HasAuthority()) return;
    if (ASyndicateGameState* GS = GetGameState<ASyndicateGameState>())
    {
        GS->Phase = ESyndicateRoundPhase::DayDiscussion;
        GS->ForceNetUpdate();
    }
}

void ASyndicateGameMode::StartSpeakingTurn(int32 SpeakingPlayerSeat)
{
    if (!HasAuthority() || !GetWorld()) return;
    CurrentSpeakingSeat = SpeakingPlayerSeat;
    SpeakingTimeRemaining = SyndicateRules::SpeakingDurationSeconds;
    GetWorldTimerManager().ClearTimer(SpeakingTimerHandle);
    GetWorldTimerManager().SetTimer(SpeakingTimerHandle, this,
        &ASyndicateGameMode::TickSpeakingTimer, 1.0f, true);
    if (ASyndicateGameState* GS = GetGameState<ASyndicateGameState>())
    {
        GS->CurrentSpeakingSeat = CurrentSpeakingSeat;
        GS->SpeakingSecondsRemaining = SpeakingTimeRemaining;
        GS->ForceNetUpdate();
    }
    OnSpeakingTurnChanged(CurrentSpeakingSeat, SpeakingTimeRemaining);
}

void ASyndicateGameMode::TickSpeakingTimer()
{
    if (!HasAuthority()) return;
    SpeakingTimeRemaining = FMath::Max(0.0f, SpeakingTimeRemaining - 1.0f);
    if (ASyndicateGameState* GS = GetGameState<ASyndicateGameState>())
    {
        GS->SpeakingSecondsRemaining = SpeakingTimeRemaining;
        GS->ForceNetUpdate();
    }
    OnSpeakingTurnChanged(CurrentSpeakingSeat, SpeakingTimeRemaining);
    if (SpeakingTimeRemaining <= 0.0f) EndSpeakingTurn();
}

void ASyndicateGameMode::EndSpeakingTurn()
{
    if (GetWorld()) GetWorldTimerManager().ClearTimer(SpeakingTimerHandle);
    CurrentSpeakingSeat = INDEX_NONE;
    SpeakingTimeRemaining = SyndicateRules::SpeakingDurationSeconds;
    if (ASyndicateGameState* GS = GetGameState<ASyndicateGameState>())
    {
        GS->CurrentSpeakingSeat = INDEX_NONE;
        GS->SpeakingSecondsRemaining = 0.0f;
        GS->ForceNetUpdate();
    }
}

bool ASyndicateGameMode::SubmitVote(ASyndicatePlayerState* Voter, ASyndicatePlayerState* Target)
{
    if (!HasAuthority() || !Voter || !Target || !Voter->bAlive || !Target->bAlive || Voter == Target)
        return false;
    ASyndicateGameState* GS = GetGameState<ASyndicateGameState>();
    if (!GS || GS->Phase != ESyndicateRoundPhase::Voting || Votes.Contains(Voter) ||
        !GS->PlayerArray.Contains(Voter) || !GS->PlayerArray.Contains(Target)) return false;
    Votes.Add(Voter, Target);
    GS->VotesCast = Votes.Num();
    GS->ForceNetUpdate();
    return true;
}

bool ASyndicateGameMode::BeginVoting()
{
    if (!HasAuthority()) return false;
    Votes.Reset();
    if (ASyndicateGameState* GS = GetGameState<ASyndicateGameState>())
    {
        GS->Phase = ESyndicateRoundPhase::Voting;
        GS->VotesCast = 0;
        GS->ForceNetUpdate();
        return true;
    }
    return false;
}

void ASyndicateGameMode::ResolveVoting()
{
    if (!HasAuthority()) return;
    TMap<ASyndicatePlayerState*, int32> Counts;
    for (const TPair<ASyndicatePlayerState*, ASyndicatePlayerState*>& Vote : Votes)
        if (IsValid(Vote.Key) && Vote.Key->bAlive && IsValid(Vote.Value) && Vote.Value->bAlive)
            Counts.FindOrAdd(Vote.Value)++;

    int32 HighestVotes = 0;
    ASyndicatePlayerState* Candidate = nullptr;
    bool bTie = false;
    for (const TPair<ASyndicatePlayerState*, int32>& Entry : Counts)
    {
        if (Entry.Value > HighestVotes) { HighestVotes = Entry.Value; Candidate = Entry.Key; bTie = false; }
        else if (Entry.Value == HighestVotes) bTie = true;
    }
    if (bTie || HighestVotes == 0) Candidate = nullptr;
    else Candidate->bAlive = false;

    Votes.Reset();
    OnVotingResolved(Candidate, bTie);
    UpdateWinState();
    if (ASyndicateGameState* GS = GetGameState<ASyndicateGameState>())
    {
        if (GS->Phase != ESyndicateRoundPhase::MatchFinished)
        {
            ++GS->RoundNumber;
            GS->Phase = ESyndicateRoundPhase::Night;
        }
        GS->VotesCast = 0;
        GS->ForceNetUpdate();
    }
}

bool ASyndicateGameMode::SubmitNightAction(ASyndicatePlayerState* Actor, ASyndicatePlayerState* Target)
{
    if (!HasAuthority() || !Actor || !Target || !Actor->bAlive || !Target->bAlive) return false;
    ASyndicateGameState* GS = GetGameState<ASyndicateGameState>();
    if (!GS || GS->Phase != ESyndicateRoundPhase::Night ||
        !GS->PlayerArray.Contains(Actor) || !GS->PlayerArray.Contains(Target)) return false;
    const bool bAllowedRole = Actor->Role == ESyndicateRole::Godfather ||
        Actor->Role == ESyndicateRole::Mafia || Actor->Role == ESyndicateRole::Doctor ||
        Actor->Role == ESyndicateRole::Detective;
    if (!bAllowedRole || (Actor->Role != ESyndicateRole::Doctor && Actor == Target)) return false;
    NightActions.Add(Actor, Target);
    return true;
}

void ASyndicateGameMode::ResolveNight()
{
    if (!HasAuthority()) return;
    ASyndicateGameState* GS = GetGameState<ASyndicateGameState>();
    if (!GS || GS->Phase != ESyndicateRoundPhase::Night) return;

    ASyndicatePlayerState* DoctorTarget = nullptr;
    TMap<ASyndicatePlayerState*, int32> MafiaVotes;
    for (const TPair<ASyndicatePlayerState*, ASyndicatePlayerState*>& Action : NightActions)
    {
        ASyndicatePlayerState* Actor = Action.Key;
        ASyndicatePlayerState* Target = Action.Value;
        if (!IsValid(Actor) || !Actor->bAlive || !IsValid(Target) || !Target->bAlive) continue;
        if (Actor->Role == ESyndicateRole::Godfather || Actor->Role == ESyndicateRole::Mafia)
            MafiaVotes.FindOrAdd(Target)++;
        else if (Actor->Role == ESyndicateRole::Doctor)
            DoctorTarget = Target;
        else if (Actor->Role == ESyndicateRole::Detective)
        {
            if (ASyndicatePlayerController* PC = Cast<ASyndicatePlayerController>(Actor->GetPlayerController()))
                PC->ClientReceiveInvestigationResult(Target->Role == ESyndicateRole::Mafia ||
                    Target->Role == ESyndicateRole::Godfather);
        }
    }

    int32 Highest = 0;
    bool bTie = false;
    ASyndicatePlayerState* MafiaTarget = nullptr;
    for (const TPair<ASyndicatePlayerState*, int32>& Entry : MafiaVotes)
    {
        if (Entry.Value > Highest) { Highest = Entry.Value; MafiaTarget = Entry.Key; bTie = false; }
        else if (Entry.Value == Highest) bTie = true;
    }
    if (bTie) MafiaTarget = nullptr;

    ASyndicatePlayerState* Eliminated = nullptr;
    if (MafiaTarget && MafiaTarget != DoctorTarget)
    {
        MafiaTarget->bAlive = false;
        MafiaTarget->ForceNetUpdate();
        Eliminated = MafiaTarget;
    }

    NightActions.Reset();
    OnNightResolved(Eliminated);
    UpdateWinState();
    if (GS->Phase != ESyndicateRoundPhase::MatchFinished)
    {
        GS->Phase = ESyndicateRoundPhase::DayDiscussion;
        GS->ForceNetUpdate();
    }
}

void ASyndicateGameMode::UpdateWinState()
{
    int32 LivingMafia = 0;
    int32 LivingOthers = 0;
    for (APlayerState* BaseState : GameState->PlayerArray)
    {
        const ASyndicatePlayerState* Player = Cast<ASyndicatePlayerState>(BaseState);
        if (!Player || !Player->bAlive) continue;
        if (Player->Role == ESyndicateRole::Mafia || Player->Role == ESyndicateRole::Godfather)
            ++LivingMafia;
        else ++LivingOthers;
    }
    if (ASyndicateGameState* GS = GetGameState<ASyndicateGameState>())
    {
        if (LivingMafia == 0 || LivingMafia >= LivingOthers)
        {
            GS->Phase = ESyndicateRoundPhase::MatchFinished;
            GS->ForceNetUpdate();
        }
    }
}
