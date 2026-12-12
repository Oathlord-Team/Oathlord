// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Oathlord.Shared.Quest.Components;
using Robust.Shared.Prototypes;

namespace Content.Oathlord.Shared.Quest.Systems;

public sealed partial class QuestSystem
{
    /// <summary>
    /// Creates a custom quest, and returns the entity made.
    /// </summary>
    /// <param name="name">The name of the quest</param>
    /// <param name="description">The description of the quest</param>
    /// <param name="authors">The author of the quest</param>
    public EntityUid CreateQuest(string name, string description, string authors)
    {
        var quest = PredictedSpawn(DummyQuest);
        var meta = MetaData(quest);

        // Entity Metadata already handles titles and descriptions for us
        _meta.SetEntityName(quest, name, meta);
        _meta.SetEntityDescription(quest, description, meta);

        SetQuestMetadata(quest, authors);

        return quest;
    }

    /// <summary>
    /// Sets relevant metadata on a quest.
    /// </summary>
    /// <param name="ent">The quest entity</param>
    /// <param name="authors">The names of the entities that have written this quest.</param>
    public void SetQuestMetadata(Entity<QuestMetadataComponent?> ent, string authors)
    {
        if (!_questMetadataQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        ent.Comp.Authors = authors;
        Dirty(ent);
    }

    /// <summary>
    /// Spawns a quest as a physical paper on a target.
    /// </summary>
    /// <param name="ent">The quest</param>
    /// <param name="target">The target to spawn it to</param>
    /// <param name="questProto">The quest prototype to spawn</param>
    public void PrintQuest(Entity<QuestMetadataComponent?> ent, EntityUid target, [ForbidLiteral] EntProtoId questProto)
    {
        if (!_questMetadataQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        var xform = Transform(target);
        var questPrint = PredictedSpawnAtPosition(questProto, xform.Coordinates);

        _paper.SetContent(questPrint, "test");
    }
}
