using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.FnosSync;

public sealed class Mapping
{
    public string JellyfinId { get; set; } = "";
    public string FnosId { get; set; } = "";
    public string Title { get; set; } = "";
}
public sealed record MappingConflict(string JellyfinId,string Title,string Reason,string? ProposedFnosId=null);
public sealed record MappingPreview(List<Mapping> Mappings,List<MappingConflict> Conflicts);

public static class MediaMatching
{
    static string Id(string value)=>Guid.TryParse(value,out var id)?id.ToString("N"):value;
    public static MappingPreview MergePreview(IEnumerable<Mapping> saved,IEnumerable<Mapping> discovered)
    {
        var combined=saved.Select(m=>new Mapping{JellyfinId=Id(m.JellyfinId),FnosId=Id(m.FnosId),Title=m.Title}).ToList();
        var candidates=discovered.Select(m=>new Mapping{JellyfinId=Id(m.JellyfinId),FnosId=Id(m.FnosId),Title=m.Title}).ToList();
        var conflicts=new List<MappingConflict>();
        foreach(var candidate in candidates)
        {
            if(candidates.Count(m=>m.JellyfinId==candidate.JellyfinId)>1||candidates.Count(m=>m.FnosId==candidate.FnosId)>1)
            {
                conflicts.Add(new MappingConflict(candidate.JellyfinId,candidate.Title,"候选映射不是一对一，未自动匹配。",candidate.FnosId));continue;
            }
            var old=combined.FirstOrDefault(m=>m.JellyfinId==candidate.JellyfinId||m.FnosId==candidate.FnosId);
            if(old is null)combined.Add(candidate);
            else if(old.JellyfinId!=candidate.JellyfinId||old.FnosId!=candidate.FnosId)
                conflicts.Add(new MappingConflict(candidate.JellyfinId,candidate.Title,"发现结果与已保存映射冲突，已保留原映射，请手动确认。",candidate.FnosId));
        }
        return new MappingPreview(combined,conflicts);
    }
    // NAS and container mount roots differ. Require the same series directory,
    // season directory and complete filename, not just a title or episode number.
    public static string EpisodePathKey(string? path)
    {
        if(string.IsNullOrWhiteSpace(path)||path.Contains("://",StringComparison.Ordinal))return "";
        var parts=path.Replace('\\','/').Split('/',StringSplitOptions.RemoveEmptyEntries);
        if(parts.Length<3||Array.Exists(parts,p=>p is "." or ".."))return "";
        return string.Join('/',parts[^3],parts[^2],parts[^1]);
    }
    public static bool SameEpisodeFile(string? local,string? remote)
    {
        var key=EpisodePathKey(local);
        return key.Length>0&&string.Equals(key,EpisodePathKey(remote),StringComparison.Ordinal);
    }
}
