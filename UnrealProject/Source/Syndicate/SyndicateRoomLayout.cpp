#include "SyndicateRoomLayout.h"
#include "Components/SceneComponent.h"

ASyndicateRoomLayout::ASyndicateRoomLayout()
{
    PrimaryActorTick.bCanEverTick = false;
    SceneRoot = CreateDefaultSubobject<USceneComponent>(TEXT("SceneRoot"));
    SetRootComponent(SceneRoot);
}

void ASyndicateRoomLayout::OnConstruction(const FTransform& Transform)
{
    Super::OnConstruction(Transform);

    for (TObjectPtr<USceneComponent>& Anchor : SeatAnchors)
    {
        if (Anchor) Anchor->DestroyComponent();
    }
    SeatAnchors.Reset();

    const int32 SafeSeatCount = FMath::Clamp(SeatCount, 7, 16);
    const float SafeRadius = FMath::Max(250.0f, TableRadius);

    for (int32 Index = 0; Index < SafeSeatCount; ++Index)
    {
        const float Angle = (2.0f * PI * static_cast<float>(Index) /
            static_cast<float>(SafeSeatCount)) - (PI * 0.5f);

        const FVector Location(
            FMath::Cos(Angle) * SafeRadius,
            FMath::Sin(Angle) * SafeRadius,
            SeatHeight);

        const FRotator FacingCenter = (-Location).Rotation();
        const FName AnchorName(*FString::Printf(TEXT("SeatAnchor_%02d"), Index + 1));
        USceneComponent* Anchor = NewObject<USceneComponent>(this, AnchorName);
        Anchor->SetupAttachment(SceneRoot);
        Anchor->SetRelativeLocation(Location);
        Anchor->SetRelativeRotation(FacingCenter);
        Anchor->RegisterComponent();
        SeatAnchors.Add(Anchor);
    }
}

USceneComponent* ASyndicateRoomLayout::GetSeatAnchor(int32 SeatIndex) const
{
    return SeatAnchors.IsValidIndex(SeatIndex) ? SeatAnchors[SeatIndex].Get() : nullptr;
}
