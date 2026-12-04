using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.FnosSync;

public sealed class PathMapping
{
    public string JellyfinPrefix { get; set; } = "";
    public string FnosPrefix { get; set; } = "";
}

public sealed record PathPreview(bool Matched,string JellyfinPath,string MappedPath,string? FnosPath,bool? SameFile,string? RuleJellyfinPrefix,string? RuleFnosPrefix,string Message);

public static class PathRouting
{
    // Compare logical paths only; never resolve or access the server filesystem.
    // Case is preserved because fnOS filesystems can contain case-distinct files.
    public static string Normalize(string? value)
    {
        if(string.IsNullOrWhiteSpace(value)||value.Contains('\0')||value.Contains("://",StringComparison.Ordinal))throw new ArgumentException("请输入绝对文件路径，不支持网址或空路径。");
        var path=value.Replace('\\','/');
        bool unc=path.StartsWith("//",StringComparison.Ordinal)&&!path.StartsWith("///",StringComparison.Ordinal);
        bool drive=path.Length>=3&&char.IsAsciiLetter(path[0])&&path[1]==':'&&path[2]=='/';
        if(!path.StartsWith('/')&&!drive)throw new ArgumentException("路径须以 /、盘符或网络共享开头。");
        var parts=path.Split('/',StringSplitOptions.RemoveEmptyEntries);
        if(parts.Any(p=>p is "." or ".."))throw new ArgumentException("路径不能包含 . 或 .. 目录。");
        if(unc&&parts.Length<2)throw new ArgumentException("网络共享路径须包含服务器和共享名称。");
        if(drive)
        {
            parts[0]=char.ToUpperInvariant(parts[0][0])+":";
            return parts.Length==1?parts[0]+"/":string.Join('/',parts);
        }
        return (unc?"//":"/")+string.Join('/',parts);
    }
    public static List<PathMapping> Validate(IEnumerable<PathMapping>? input)
    {
        var rules=new List<PathMapping>();
        foreach(var rule in input??Array.Empty<PathMapping>())
        {
            if(rule is null)throw new ArgumentException("路径规则不能为空。");
            rules.Add(new PathMapping{JellyfinPrefix=Normalize(rule.JellyfinPrefix?.Trim()),FnosPrefix=Normalize(rule.FnosPrefix?.Trim())});
            if(rules.Count>100)throw new ArgumentException("最多保存 100 条路径规则。");
        }
        if(rules.GroupBy(r=>r.JellyfinPrefix,StringComparer.Ordinal).Any(g=>g.Count()>1))throw new ArgumentException("同一个 Jellyfin 路径前缀只能配置一条规则。");
        if(rules.GroupBy(r=>r.FnosPrefix,StringComparer.Ordinal).Any(g=>g.Count()>1))throw new ArgumentException("同一个飞牛路径前缀不能对应多个 Jellyfin 前缀。");
        return rules;
    }
    static bool Under(string path,string prefix)=>path==prefix||path.StartsWith(prefix.EndsWith('/')?prefix:prefix+"/",StringComparison.Ordinal);
    static string Replace(string path,string from,string to)
    {
        var tail=path[from.Length..].TrimStart('/');
        return tail.Length==0?to:to.TrimEnd('/')+"/"+tail;
    }
    static PathMapping? Select(string path,IReadOnlyList<PathMapping> rules,bool reverse)=>rules
        .Where(r=>Under(path,reverse?r.FnosPrefix:r.JellyfinPrefix))
        .OrderByDescending(r=>(reverse?r.FnosPrefix:r.JellyfinPrefix).Length).FirstOrDefault();
    public static PathPreview Preview(string? local,string? remote,IReadOnlyList<PathMapping> rules)
    {
        var path=Normalize(local);var target=string.IsNullOrWhiteSpace(remote)?null:Normalize(remote);
        var rule=Select(path,rules,false);
        if(rule is null)return new(false,path,"",target,null,null,null,"没有规则覆盖这个 Jellyfin 路径。");
        var mapped=Replace(path,rule.JellyfinPrefix,rule.FnosPrefix);
        var back=Select(mapped,rules,true);
        if(back is null||Replace(mapped,back.FnosPrefix,back.JellyfinPrefix)!=path)
            return new(false,path,mapped,target,null,rule.JellyfinPrefix,rule.FnosPrefix,"嵌套规则产生了反向映射冲突，请调整路径前缀。");
        bool? same=target is null?null:mapped==target;
        return new(true,path,mapped,target,same,rule.JellyfinPrefix,rule.FnosPrefix,same is null?"已转换；发现映射时会核对飞牛真实文件路径。":same.Value?"两端文件路径一致。":"转换结果与飞牛文件路径不一致。");
    }
    public static bool SameFile(string? local,string? remote,IReadOnlyList<PathMapping> rules)
    {
        try{return Preview(local,remote,rules).SameFile is true;}
        catch(ArgumentException){return false;}
    }
}
