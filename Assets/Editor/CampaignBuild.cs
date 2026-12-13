using System;
using UnityEngine;

public static class CampaignBuild
{
    public static void Build()
    {
        var campaign=CampaignEditorWindow.EnsureAsset();campaign.Validate();
        var naruto=campaign.World(TeamGame.Maps.MapTheme.LeafVillage);
        if(naruto.levels.Count<3)throw new Exception("Expected three Naruto levels");
        Debug.Log("CAMPAIGN_CONFIG_PASS: editable worlds / level groups / health / speed / persistent abilities");
        AbilitiesBuild.Build();
        Debug.Log("CAMPAIGN_BUILD_SUCCEEDED");
    }
}
