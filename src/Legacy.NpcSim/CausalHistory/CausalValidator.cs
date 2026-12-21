using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace Legacy.NpcSim.CausalHistory;

public sealed class CausalValidator
{
    private readonly ICausalGraph _graph;

    public CausalValidator(ICausalGraph graph) => _graph = graph;

    public ValidationResult Validate(HistoricalEvent sourceEvent, CausalLink link)
    {
        // sourceEvent = the event CONTAINING the link (the effect)
        // link.TargetEventId = the cause/enabler/motive (the earlier event)

        if (!_graph.TryGetEvent(link.TargetEventId, out var targetEvent))
            return ValidationResult.Invalid($"Target event {link.TargetEventId} not found in causal graph");

        // 1. Chronological ordering: cause must precede or be simultaneous with effect
        //    sourceEvent = effect, targetEvent = cause
        if (link.IsTemporalCausal())
        {
            if (targetEvent.GameTimeSeconds > sourceEvent.GameTimeSeconds)
                return ValidationResult.Invalid($"Cause {link.TargetEventId} occurs after effect {sourceEvent.Id}");

            if (targetEvent.GameTimeSeconds == sourceEvent.GameTimeSeconds)
            {
                // Simultaneous: use deterministic sequence index
                if (targetEvent.SequenceIndex >= sourceEvent.SequenceIndex)
                    return ValidationResult.Invalid($"Simultaneous cause {targetEvent.Id} has sequence index >= effect {sourceEvent.Id}");
            }
        }

        // 2. Cycle detection for causal edges
        if (link.IsCausal() && _graph.WouldCreateCycle(sourceEvent.Id, link.TargetEventId))
            return ValidationResult.Invalid($"Adding {link.Type} from {sourceEvent.Id} to {link.TargetEventId} would create a causal cycle");

        // 3. Confidence bounds
        if (!float.IsFinite(link.Confidence) || link.Confidence < 0f || link.Confidence > 1f)
            return ValidationResult.Invalid("Confidence must be a finite value in [0, 1]");

        // 4. Contradiction edges only between claims (not authoritative events in Stage 3A)
        if (link.Type == CausalLinkType.Contradicts)
        {
            if (sourceEvent.IsVerified && targetEvent.IsVerified)
                return ValidationResult.Invalid("Authoritative events cannot contradict; use claims instead (future stage)");
        }

        return ValidationResult.Valid();
    }
}
