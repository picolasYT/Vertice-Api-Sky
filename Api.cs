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
public record Settings(string Endpoint, string Key, string Model, string VisionModel, bool Speak, bool Top,string Fallback="");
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
public sealed class ProviderException : Exception {
    public int Status {get;} public string Code {get;} public TimeSpan? RetryAfter {get;}
    public bool Transient => Status==408||Status==429||Status>=500;
    public ProviderException(int status,string code,string message,TimeSpan? retryAfter=null):base(message){Status=status;Code=code;RetryAfter=retryAfter;}
}
public sealed class VerticeClient {
    static readonly HttpClient SharedHttp = new(){Timeout=Timeout.InfiniteTimeSpan};
    readonly HttpClient http; readonly string endpoint,key;
    public VerticeClient(string url,string key,HttpClient? transport=null) {
        if(!Uri.TryCreate(url.Trim().TrimEnd('/'),UriKind.Absolute,out var u)||u.Scheme!="https"||!string.IsNullOrEmpty(u.UserInfo)||!string.IsNullOrEmpty(u.Query)||!string.IsNullOrEmpty(u.Fragment))throw new ArgumentException("Ingresá un endpoint HTTPS válido, terminado en /v1.");
        endpoint=u.AbsoluteUri.TrimEnd('/');this.key=key;http=transport??SharedHttp;
    }
    HttpRequestMessage Request(HttpMethod method,string path,object? data=null){
        var req=new HttpRequestMessage(method,endpoint+path);
        if(!string.IsNullOrWhiteSpace(key))req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",key);
        if(data!=null)req.Content=new StringContent(JsonSerializer.Serialize(data),Encoding.UTF8,"application/json");
        return req;
    }
    static string Field(JsonElement x,string k)=>x.ValueKind==JsonValueKind.Object&&x.TryGetProperty(k,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
    static ProviderException Error(int status,string body,TimeSpan? retry=null){
        string code="",message="";try{using var doc=JsonDocument.Parse(body);var root=doc.RootElement;var err=root.ValueKind==JsonValueKind.Object&&root.TryGetProperty("error",out var e)?e:root;code=Field(err,"code");if(code.Length==0)code=Field(root,"code");message=Field(err,"message");if(message.Length==0)message=Field(root,"message");}catch(JsonException){}
        string friendly=status switch{429=>"El proveedor alcanzó su límite de solicitudes (HTTP 429).",401=>"La API key fue rechazada (HTTP 401).",403=>"Vértice denegó el acceso a este modelo (HTTP 403).",408=>"El proveedor agotó el tiempo de espera (HTTP 408).",>=500=>"El proveedor está temporalmente indisponible (HTTP "+status+").",_=>"Vértice devolvió HTTP "+status+"."};
        if(code.Length>0)friendly+=" Código: "+code[..Math.Min(code.Length,100)]+".";
        if(status==429&&retry.HasValue)friendly+=$" Volvé a intentar en aproximadamente {Math.Ceiling(retry.Value.TotalSeconds)} s.";
        if(status!=429&&message.Length>0)friendly+=" "+message[..Math.Min(message.Length,180)];
        return new(status,code,friendly,retry);
    }
    static async Task Check(HttpResponseMessage response,CancellationToken ct){
        if(response.IsSuccessStatusCode)return;var raw=await response.Content.ReadAsStringAsync(ct);
        var retry=response.Headers.RetryAfter;TimeSpan? delay=retry?.Delta;if(delay==null&&retry?.Date is DateTimeOffset d)delay=d-DateTimeOffset.UtcNow;if(delay<TimeSpan.Zero)delay=TimeSpan.Zero;
        throw Error((int)response.StatusCode,raw,delay);
    }
    static void CheckPayload(JsonElement root){
        if(root.ValueKind==JsonValueKind.Object&&root.TryGetProperty("error",out var error)&&error.ValueKind is not JsonValueKind.Null and not JsonValueKind.False){var code=Field(error,"code");var status=code.Contains("rate_limit",StringComparison.OrdinalIgnoreCase)?429:502;throw Error(status,root.GetRawText());}
    }
    static string Content(JsonElement item){
        if(!item.TryGetProperty("content",out var c))return "";
        if(c.ValueKind==JsonValueKind.String)return c.GetString()??"";
        if(c.ValueKind==JsonValueKind.Array)return string.Concat(c.EnumerateArray().Select(v=>Field(v,"text")));
        if(c.ValueKind==JsonValueKind.Object)return c.GetRawText();return "";
    }
    public async Task<string[]> Models(CancellationToken ct){
        using var req=Request(HttpMethod.Get,"/models");using var res=await http.SendAsync(req,ct);await Check(res,ct);
        using var doc=JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));CheckPayload(doc.RootElement);
        return doc.RootElement.GetProperty("data").EnumerateArray().Select(x=>x.GetProperty("id").GetString()).OfType<string>().Distinct().Order().ToArray();
    }
    public async Task<string> Complete(string model,List<object> messages,Action<int> progress,CancellationToken ct,Action<string>? status=null,TimeSpan? firstTimeout=null,TimeSpan? idleTimeout=null){
        var first=firstTimeout??TimeSpan.FromSeconds(50);var idle=idleTimeout??TimeSpan.FromSeconds(35);
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(ct);deadline.CancelAfter(first);var token=deadline.Token;
        bool received=false;var sb=new StringBuilder();var toolName=new StringBuilder();var toolArgs=new StringBuilder();
        try{
            status?.Invoke("Conectando con "+model);using var req=Request(HttpMethod.Post,"/chat/completions",new{model,messages,stream=true});
            using var res=await http.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,token);await Check(res,token);status?.Invoke("Esperando respuesta de "+model);
            if(res.Content.Headers.ContentType?.MediaType!="text/event-stream"){
                using var doc=JsonDocument.Parse(await res.Content.ReadAsStringAsync(token));var root=doc.RootElement;CheckPayload(root);
                if(!root.TryGetProperty("choices",out var choices)||choices.ValueKind!=JsonValueKind.Array||choices.GetArrayLength()==0)throw new ProviderException(502,"empty_response","El proveedor no devolvió opciones de respuesta.");
                var choice=choices[0];var item=choice.TryGetProperty("message",out var msg)?msg:choice;
                var content=Content(item);if(content.Length==0&&item.TryGetProperty("tool_calls",out var calls)&&calls.ValueKind==JsonValueKind.Array&&calls.GetArrayLength()==1&&calls[0].TryGetProperty("function",out var fn))return Decision.ToolJson(Field(fn,"name"),Field(fn,"arguments"));
                if(string.IsNullOrWhiteSpace(content))throw new ProviderException(502,"empty_response","El modelo no devolvió texto utilizable.");
                progress(content.Length);return content;
            }
            using var reader=new StreamReader(await res.Content.ReadAsStreamAsync(token));
            while(await reader.ReadLineAsync(token) is string line){
                if(!line.StartsWith("data:",StringComparison.Ordinal))continue;var payload=line[5..].Trim();
                if(payload=="[DONE]")break;if(payload.Length==0)continue;
                using var doc=JsonDocument.Parse(payload);var root=doc.RootElement;CheckPayload(root);
                if(!root.TryGetProperty("choices",out var choices)||choices.ValueKind!=JsonValueKind.Array||choices.GetArrayLength()==0)continue;
                var choice=choices[0];var item=choice.TryGetProperty("delta",out var delta)?delta:choice.TryGetProperty("message",out var message)?message:choice;
                var content=Content(item);bool activity=content.Length>0||Field(item,"reasoning_content").Length>0||Field(item,"reasoning").Length>0;
                if(item.TryGetProperty("tool_calls",out var calls)&&calls.ValueKind==JsonValueKind.Array&&calls.GetArrayLength()>0){foreach(var call in calls.EnumerateArray()){if(call.TryGetProperty("index",out var idx)&&idx.ValueKind==JsonValueKind.Number&&idx.GetInt32()!=0)throw new ProviderException(502,"multiple_actions","El modelo sugirió varias acciones. Se requiere una sola.");if(call.TryGetProperty("function",out var fn)){toolName.Append(Field(fn,"name"));toolArgs.Append(Field(fn,"arguments"));activity=true;}}}
                if(activity){received=true;deadline.CancelAfter(idle);}
                if(content.Length>0){sb.Append(content);progress(sb.Length);}else if(activity)status?.Invoke("El modelo está procesando");
                if(sb.Length>100000||toolArgs.Length>20000)throw new ProviderException(502,"response_too_large","La respuesta superó el límite de seguridad.");
            }
            if(sb.Length>0)return sb.ToString();if(toolName.Length>0)return Decision.ToolJson(toolName.ToString(),toolArgs.ToString());
            throw new ProviderException(502,"empty_response","El modelo no devolvió una respuesta utilizable.");
        }catch(OperationCanceledException)when(!ct.IsCancellationRequested){
            throw new ProviderException(408,received?"stream_idle":"first_token_timeout",received?$"La respuesta se interrumpió durante {idle.TotalSeconds:0} s. No se ejecutó ninguna acción.":$"El modelo no respondió en {first.TotalSeconds:0} s. Retomá la tarea o seleccioná otro modelo.");
        }catch(HttpRequestException){throw new ProviderException(503,"connection_error","No se pudo conectar con Vértice. Revisá tu conexión y retomá la tarea.");}
        catch(JsonException){throw new ProviderException(502,"invalid_payload","El proveedor devolvió un mensaje inválido. Retomá o cambiá de modelo.");}
    }
}
public record Decision(string Answer,string Action,string Label,int? X,int? Y,string Target,int Monitor=1,int? X2=null,int? Y2=null,bool Done=true,bool Valid=true) {
    static readonly HashSet<string> Actions=new(StringComparer.OrdinalIgnoreCase){"none","point","draw","click","double_click","scroll","type","key","open"};
    static JsonElement Get(JsonElement e,params string[] names){if(e.ValueKind!=JsonValueKind.Object)return default;foreach(var p in e.EnumerateObject())if(names.Any(n=>string.Equals(n,p.Name,StringComparison.OrdinalIgnoreCase)))return p.Value;return default;}
    static string Str(JsonElement e,params string[] names){var v=Get(e,names);return v.ValueKind==JsonValueKind.String?v.GetString()??"":"";}
    static int? Num(JsonElement e,int min,int max,params string[] names){var v=Get(e,names);int n=0;bool ok=v.ValueKind==JsonValueKind.Number?v.TryGetInt32(out n):v.ValueKind==JsonValueKind.String&&int.TryParse(v.GetString(),out n);return ok&&n>=min&&n<=max?n:null;}
    static IEnumerable<string> Objects(string raw){
        int start=-1,depth=0;bool quoted=false,escape=false;
        for(int i=0;i<raw.Length;i++){char ch=raw[i];if(depth==0){if(ch=='{'){start=i;depth=1;quoted=false;escape=false;}continue;}if(quoted){if(escape)escape=false;else if(ch=='\\')escape=true;else if(ch=='"')quoted=false;continue;}if(ch=='"'){quoted=true;continue;}if(ch=='{')depth++;else if(ch=='}'&&--depth==0)yield return raw.Substring(start,i-start+1);}
    }
    static string Canonical(string action)=>action.Trim().ToLowerInvariant().Replace("-","_").Replace(" ","_") switch{"launch" or "open_app" or "abrir"=>"open","doubleclick"=>"double_click","write" or "typing"=>"type","press_key"=>"key","annotate"=>"draw","no_action"=>"none",var a=>a};
    static string TargetName(string target)=>target.Trim().ToLowerInvariant() switch{"calculadora" or "calc" or "calc.exe"=>"calculator","bloc de notas" or "notepad.exe"=>"notepad","explorador" or "explorer.exe"=>"explorer","configuración" or "configuracion"=>"settings",_=>target.Trim()};
    public static Decision Parse(string raw){
        if(string.IsNullOrWhiteSpace(raw))return Invalid();
        var found=false;
        foreach(var json in Objects(raw)){
            try{
                using var doc=JsonDocument.Parse(json);var root=doc.RootElement;var value=Get(root,"action","tool");var answer=Str(root,"answer","response","message","text");
                if(value.ValueKind==JsonValueKind.Undefined&&answer.Length==0)continue;found=true;
                var a=value.ValueKind==JsonValueKind.Object?value:root;
                var action=Canonical(value.ValueKind==JsonValueKind.String?value.GetString()??"":Str(a,"type","name","action"));
                if(action.Length==0&&value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)action="none";
                if(!Actions.Contains(action))return Invalid();
                string target=Str(a,"target","app","url","value","text","key");if(target.Length==0)target=Str(root,"target");if(action=="open")target=TargetName(target);
                string label=Str(a,"label","description");if(label.Length==0)label=Str(root,"label");if(label.Length==0)label=target;
                var done=Get(root,"done");bool isDone=done.ValueKind!=JsonValueKind.False&&!(done.ValueKind==JsonValueKind.String&&string.Equals(done.GetString(),"false",StringComparison.OrdinalIgnoreCase));
                if(answer.Length==0&&action=="none")answer="El modelo no proporcionó una respuesta de texto.";
                if(answer.Length==0&&action!="none")answer="Acción propuesta: "+(label.Length>0?label:action)+".";
                return new(answer,action,label,Num(a,0,1000,"x"),Num(a,0,1000,"y"),target,Num(a,1,64,"monitor","screen")??Num(root,1,64,"monitor","screen")??1,Num(a,0,1000,"x2"),Num(a,0,1000,"y2"),isDone);
            }catch(JsonException){found=true;}
        }
        if(found||raw.Contains("\"action\"",StringComparison.OrdinalIgnoreCase)||raw.Contains("\"target\"",StringComparison.OrdinalIgnoreCase)||raw.TrimStart().StartsWith("```json",StringComparison.OrdinalIgnoreCase))return Invalid();
        return new(raw.Trim(),"none","",null,null,"");
    }
    static Decision Invalid()=>new("El modelo devolvió un formato de acción inválido. No se ejecutó nada; retomá o seleccioná otro modelo.","none","",null,null,"",Done:false,Valid:false);
    public static string ToolJson(string name,string args){
        try{using var d=JsonDocument.Parse(args);return JsonSerializer.Serialize(new{action=new{type=name,target=Str(d.RootElement,"target","app","url","text","key"),label=Str(d.RootElement,"label"),x=Num(d.RootElement,0,1000,"x"),y=Num(d.RootElement,0,1000,"y"),x2=Num(d.RootElement,0,1000,"x2"),y2=Num(d.RootElement,0,1000,"y2"),monitor=Num(d.RootElement,1,64,"monitor")??1},done=true});}catch(JsonException){return "{\"action\":null,\"target\":null, broken}";}
    }
}
public static class LocalCommands {
    public static string? OpenTarget(string request){
        var s=request.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        s=string.Concat(s.Where(c=>System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c)!=System.Globalization.UnicodeCategory.NonSpacingMark)).Normalize(NormalizationForm.FormC).TrimEnd('.','!','?');
        s=System.Text.RegularExpressions.Regex.Replace(s,@"\s+"," ");
        s=System.Text.RegularExpressions.Regex.Replace(s,@"^(por favor,? )?(abri|abre|abrime|abrir|open|inicia|ejecuta) (la |el |una |the )?","");
        if(s==request.Trim().ToLowerInvariant()||!System.Text.RegularExpressions.Regex.IsMatch(request.Trim(),@"^(por favor,? )?(abr[ií]|abre|abrime|abrir|open|inicia|ejecuta)\s",System.Text.RegularExpressions.RegexOptions.IgnoreCase))return null;
        if(s.EndsWith(", por favor"))s=s[..^11].Trim();else if(s.EndsWith(" por favor"))s=s[..^10].Trim();
        return s switch{"calculadora" or "calculator"=>"calculator","bloc de notas" or "notepad"=>"notepad","explorador de archivos" or "explorador" or "file explorer"=>"explorer","configuracion" or "settings"=>"settings",_=>null};
    }
}
