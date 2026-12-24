using Legacy.NpcSim.AI;
using Legacy.NpcSim.Needs;

namespace Legacy.NpcSim.Social;

public enum SocialIntent { Greeting, OfferSupport }
public enum SocialOutcomeKind { AcceptedGreeting, AcceptedSupport, BriefAcknowledgement, RejectedApproach }

public sealed record SocialInteractionOutcome(
    SocialIntent Intent,
    SocialOutcomeKind Kind,
    float InitiatorValence,
    float ReceiverValence,
    float InitiatorRespectSignal,
    float ReceiverRespectSignal,
    float ReceiverDependenceSignal);

/// <summary>Interprets the same social event separately for each participant.</summary>
public static class SocialOutcomeInterpreter
{
    public static SocialInteractionOutcome Interpret(NpcRecord initiator, NpcRecord receiver,
        SocialResponse receiverResponse)
    {
        ArgumentNullException.ThrowIfNull(initiator);
        ArgumentNullException.ThrowIfNull(receiver);
        float receiverNeed = receiver.Needs.Get(NeedType.Social).Value;
        initiator.Relationships.TryGet(receiver.StableId, out var priorRelationship);
        float expectedAcceptance = Math.Clamp(0.35f + initiator.Personality.Extraversion * 0.25f
            + (priorRelationship?.Trust ?? 0.5f) * 0.20f + (priorRelationship?.Familiarity ?? 0f) * 0.20f,
            0.2f, 0.95f);
        var intent = receiver.Needs.Get(NeedType.Purpose).Value < 0.35f
            ? SocialIntent.OfferSupport : SocialIntent.Greeting;
        if (receiverResponse == SocialResponse.Avoid)
            return new(intent, SocialOutcomeKind.RejectedApproach, -0.10f - 0.24f * expectedAcceptance,
                receiver.Personality.Conscientiousness * 0.06f,
                0.08f, receiver.Personality.Conscientiousness * 0.12f, 0f);
        if (receiverResponse == SocialResponse.Observe)
        {
            float receiverValence = (1f - receiverNeed) * 0.15f
                + (initiator.Personality.Agreeableness - 0.5f) * 0.10f
                - (receiver.Personality.Extraversion < 0.3f && receiverNeed > 0.6f ? 0.12f : 0f);
            return new(intent, SocialOutcomeKind.BriefAcknowledgement, 0.10f * (0.55f - expectedAcceptance),
                Math.Clamp(receiverValence, -0.3f, 0.3f), 0.03f, 0.05f, 0f);
        }

        if (intent == SocialIntent.OfferSupport)
            return new(intent, SocialOutcomeKind.AcceptedSupport, 0.12f, 0.34f,
                0.08f, 0.16f, Math.Clamp(0.3f + (0.5f - receiver.Needs.Get(NeedType.Purpose).Value), 0f, 0.8f));

        float initiatorValence = Math.Clamp(0.12f + 0.15f * (1f - expectedAcceptance)
            + (receiver.Personality.Agreeableness - 0.5f) * 0.10f, -0.2f, 0.4f);
        float receiverValenceAccepted = Math.Clamp((1f - receiverNeed) * 0.22f
            + (initiator.Personality.Agreeableness - 0.5f) * 0.12f
            - (receiver.Personality.Extraversion < 0.3f && receiverNeed > 0.6f ? 0.10f : 0f), -0.3f, 0.4f);
        return new(intent, SocialOutcomeKind.AcceptedGreeting, initiatorValence, receiverValenceAccepted,
            0.05f, 0.06f, 0f);
    }
}
