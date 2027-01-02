#pragma once

#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "SyndicateRoomLayout.generated.h"

class USceneComponent;

UCLASS(Blueprintable)
class SYNDICATE_API ASyndicateRoomLayout : public AActor
{
    GENERATED_BODY()

public:
    ASyndicateRoomLayout();

    UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category="Syndicate|Room")
    TObjectPtr<USceneComponent> SceneRoot;

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category="Syndicate|Room", meta=(ClampMin="7", ClampMax="16"))
    int32 SeatCount = 7;

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category="Syndicate|Room", meta=(ClampMin="250.0"))
    float TableRadius = 500.0f;

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category="Syndicate|Room")
    float SeatHeight = 0.0f;

    UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category="Syndicate|Room")
    TArray<TObjectPtr<USceneComponent>> SeatAnchors;

    virtual void OnConstruction(const FTransform& Transform) override;

    UFUNCTION(BlueprintPure, Category="Syndicate|Room")
    USceneComponent* GetSeatAnchor(int32 SeatIndex) const;
};
