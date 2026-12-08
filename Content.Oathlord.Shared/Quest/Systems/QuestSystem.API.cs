// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Oathlord.Shared.Quest.Components;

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

    public void SetQuestMetadata(Entity<QuestMetadataComponent?> ent, string authors)
    {
        if (!_questMetadataQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        ent.Comp.Authors = authors;
        Dirty(ent);
    }
}
