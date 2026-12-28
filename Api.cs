using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;

namespace VerticeSky;
public record Settings(string Endpoint, string Key, string Model, string VisionModel, bool Speak, bool Top);
public static class SettingsStore {
    public const string DefaultUrl = "https://vertice-api-u7tm.onrender.com/v1";
    static string PathName => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VerticeSky2", "settings.json");
    public static Settings Load() {
        try { var s=JsonSerializer.Deserialize<Settings>(File.ReadAllText(PathName))!; return s with {Key=Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(s.Key),null,DataProtectionScope.CurrentUser))}; }
        catch { return new(DefaultUrl,"","","",false,false); }
    }
    public static void Save(Settings s) {
        Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
        var enc=Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(s.Key),null,DataProtectionScope.CurrentUser));
        File.WriteAllText(PathName,JsonSerializer.Serialize(s with {Key=enc}));
    }
}
public sealed class VerticeClient {
    static readonly HttpClient Http = new(){ Timeout=TimeSpan.FromMinutes(3) };
    readonly string endpoint,key;
    public VerticeClient(string url,string key) {
        if (!Uri.TryCreate(url.Trim().TrimEnd('/'),UriKind.Absolute,out var u) || u.Scheme!="https" || !string.IsNullOrEmpty(u.UserInfo) || !string.IsNullOrEmpty(u.Query) || !string.IsNullOrEmpty(u.Fragment))
            throw new ArgumentException("Ingresá un endpoint HTTPS válido, terminado en /v1.");
        endpoint=u.AbsoluteUri.TrimEnd('/'); this.key=key;
    }
    HttpRequestMessage Request(HttpMethod method,string path,object? data=null) {
        var req=new HttpRequestMessage(method,endpoint+path);
        if(!string.IsNullOrWhiteSpace(key)) req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",key);
        if(data!=null) req.Content=new StringContent(JsonSerializer.Serialize(data),Encoding.UTF8,"application/json");
        return req;
    }
    static async Task Check(HttpResponseMessage res,CancellationToken ct) {
        if(res.IsSuccessStatusCode)return;
        var msg=await res.Content.ReadAsStringAsync(ct);
        if(msg.Length>300)msg=msg[..300];
        throw new InvalidOperationException($"Vértice respondió HTTP {(int)res.StatusCode}: {msg}");
    }
    public async Task<string[]> Models(CancellationToken ct) {
        using var req=Request(HttpMethod.Get,"/models"); using var res=await Http.SendAsync(req,ct); await Check(res,ct);
        using var doc=JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        return doc.RootElement.GetProperty("data").EnumerateArray().Select(x=>x.GetProperty("id").GetString()).OfType<string>().Distinct().Order().ToArray();
    }
    public async Task<string> Complete(string model,List<object> messages,Action<int> progress,CancellationToken ct) {
        using var req=Request(HttpMethod.Post,"/chat/completions",new {model,messages,stream=true});
        using var res=await Http.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,ct);
        await Check(res,ct);
        if(res.Content.Headers.ContentType?.MediaType!="text/event-stream"){
            using var d=JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
            return d.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()??"";
        }
        using var reader=new StreamReader(await res.Content.ReadAsStreamAsync(ct));
        var sb=new StringBuilder();
        while(await reader.ReadLineAsync(ct) is string line) {
            if(!line.StartsWith("data:"))continue;
            var payload=line[5..].Trim(); if(payload=="[DONE]")break; if(payload.Length==0)continue;
            using var doc=JsonDocument.Parse(payload); var root=doc.RootElement;
            if(root.TryGetProperty("error",out var err))throw new InvalidOperationException(err.ToString());
            if(root.TryGetProperty("choices",out var choices)&&choices.GetArrayLength()>0&&choices[0].TryGetProperty("delta",out var delta)&&delta.TryGetProperty("content",out var content)&&content.ValueKind==JsonValueKind.String) {
                sb.Append(content.GetString()); progress(sb.Length);
            }
        }
        if(sb.Length==0)throw new InvalidOperationException("El modelo no devolvió texto.");
        return sb.ToString();
    }
}
public record Decision(string Answer,string Action,string Label,int? X,int? Y,string Target,int Monitor=1,int? X2=null,int? Y2=null,bool Done=true) {
    public static Decision Parse(string raw) {
        try {
            var start=raw.IndexOf('{'); var end=raw.LastIndexOf('}'); if(start<0||end<=start)throw new FormatException();
            using var d=JsonDocument.Parse(raw[start..(end+1)]); var r=d.RootElement;
            string Str(string k)=>r.TryGetProperty(k,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
            int? Num(string k)=>r.TryGetProperty(k,out var v)&&v.TryGetInt32(out var n)&&n>=0&&n<=1000?n:null;
            return new(Str("answer"),Str("action").ToLowerInvariant(),Str("label"),Num("x"),Num("y"),Str("target"),r.TryGetProperty("monitor",out var m)&&m.TryGetInt32(out var mi)&&mi>0?mi:1,Num("x2"),Num("y2"),!r.TryGetProperty("done",out var done)||done.ValueKind!=JsonValueKind.False);
        } catch {return new(raw,"none","",null,null,"");}
    }
}