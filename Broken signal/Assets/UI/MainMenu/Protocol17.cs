using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TornSignal
{
    [Serializable]
    public sealed class Protocol17
    {
        [Serializable]
        public class Document
        {
            [Tooltip("Абсолютный путь. Папки определяются по пути файла.")]
            public string path;
            [Min(0)] public int level;
            [TextArea(3,14)] public string text;
            [Header("Загадка (оставьте фрагмент пустым для обычного файла)")]
            public string fragment;
            public string[] answers;
            [TextArea] public string hint;
            public bool playKnock;
        }

        public Document[] files;
        public AudioClip knock;
        [TextArea] public string help = "ls   Список файлов\ncd   Перейти в папку (.. назад, / корень)\npwd  Текущий путь\ncat  Читать файл\nrecover <ответ>  Восстановить\nhint  Подсказка\nkey   Фрагменты\ndecrypt <ключ>  Расшифровать\nTab — дополнить команду или путь.";
        [TextArea] public string notice = "[!] Повреждённый архив. Введите recover.";
        public string locked = "Доступ закрыт.";
        public string wrong = "Ответ не подошёл. Введите hint.";
        public string restored = "Фрагмент восстановлен.";
        public string unlocked = "ПРОТОКОЛ 17 ВОССТАНОВЛЕН.\n> cat /.hidden/truth.txt";
        public string missing = "Путь не найден. Введите ls.";
        public string prompt = "Введите recover <ответ>.";
        public string decrypt = "Ключ собран. Введите decrypt <ключ>.";
        public string channel = "Нужен канал {0:00}.";
        public string directory = "Папка";
        const string Prefix = "TornSignal.Protocol17.";
        const string Hidden = "/.hidden";
        const string Commands = "ls cd pwd cat recover hint key decrypt help status whoami date alice archive read clear exit";
        public string Path { get; private set; } = "/";
        public bool KnockRequested { get; private set; }
        [NonSerialized] Document active;
        int Count => PlayerPrefs.GetInt(Prefix+"Count",0);
        bool Open => PlayerPrefs.GetInt(Prefix+"Open",0)==1;
        IEnumerable<Document> Documents => files.Where(f=>f!=null && !string.IsNullOrWhiteSpace(f.path));
        IEnumerable<Document> Puzzles => Documents.Where(f=>!string.IsNullOrWhiteSpace(f.fragment));
        Document Next => Puzzles.Skip(Count).FirstOrDefault();
        static bool Passed(int n) => n==0 || LevelProgress.Best("Level-"+n)>0;
        static bool Secret(string path) => path==Hidden || path.StartsWith(Hidden+"/",StringComparison.Ordinal);
        static void Save(string key,int value)
        {
            PlayerPrefs.SetInt(Prefix+key,value);
            PlayerPrefs.Save();
            LevelMusic.Sound(AudioCue.Success);
        }

        string Resolve(string arg)
        {
            var parts = new List<string>();
            foreach(var part in (arg.StartsWith("/") ? arg : Path+"/"+arg).Split('/'))
            {
                if(part=="" || part==".") continue;
                if(part=="..") { if(parts.Count>0) parts.RemoveAt(parts.Count-1); }
                else parts.Add(part);
            }
            return "/" + string.Join("/",parts);
        }

        IEnumerable<string> Children(string folder)
        {
            if(Secret(folder) && !Open) return Array.Empty<string>();
            string prefix = folder.TrimEnd('/')+"/";
            return Documents.Select(f=>f.path.ToLowerInvariant()).Where(p=>p.StartsWith(prefix,StringComparison.Ordinal))
                .Select(p=>p.Substring(prefix.Length).Split('/')[0]).Distinct();
        }

        bool IsFolder(string path) => path=="/" || Children(path).Any();
        string List(string folder)
        {
            if(Secret(folder) && !Open) return locked;
            if(!IsFolder(folder)) return missing;
            return string.Join("\n",Children(folder).Select(name=>{
                string path=folder.TrimEnd('/')+"/"+name;
                if(Secret(path) && !Open) return "[DIR] "+name+" [LOCKED]";
                return (IsFolder(path) ? "[DIR] " : "      ")+name;
            }));
        }

        public string Complete(string input)
        {
            string[] parts=input.ToLowerInvariant().Split(new[]{' '},2);
            string prefix="", token=parts[0];
            IEnumerable<string> options=Commands.Split(' ');
            if(parts.Length==2)
            {
                if(parts[0]!="cd" && parts[0]!="ls" && parts[0]!="cat") return input;
                int cut=parts[1].LastIndexOf('/')+1;
                string folder=parts[1].Substring(0,cut);
                token=parts[1].Substring(cut);
                prefix=parts[0]+" "+folder;
                options=Children(Resolve(folder)).Where(n=>parts[0]!="cd" || IsFolder(Resolve(folder+n)));
            }
            var matches=options.Where(n=>n.StartsWith(token,StringComparison.Ordinal)).ToArray();
            if(matches.Length==0) return input;
            string common=matches[0];
            while(matches.Any(n=>!n.StartsWith(common,StringComparison.Ordinal))) common=common.Substring(0,common.Length-1);
            return prefix+common;
        }

        string Key() => string.Join(" ",Puzzles.Select((f,i)=>"[ "+(i<Count ? f.fragment : "_")+" ]"));
        string Guide()
        {
            if(Open) return unlocked;
            var next=Next;
            if(next==null) return decrypt;
            return Passed(next.level) ? "> cat "+next.path : channel.Replace("{0:00}",next.level.ToString("00"));
        }

        string Fail(string message)
        {
            LevelMusic.Sound(AudioCue.Error);
            return message;
        }

        string Read(string path)
        {
            if(Secret(path) && !Open) return Fail(locked);
            var file=Documents.FirstOrDefault(f=>string.Equals(f.path,path,StringComparison.OrdinalIgnoreCase));
            if(file==null) return Fail(missing);
            if(!Passed(file.level)) return Fail(channel.Replace("{0:00}",file.level.ToString("00")));
            bool puzzle=!string.IsNullOrWhiteSpace(file.fragment);
            if(puzzle && file!=Next && !Puzzles.Take(Count).Contains(file)) return Fail(Guide());
            KnockRequested=file.playKnock;
            if(!puzzle || file!=Next) return file.text;
            active=file;
            return file.text+"\n"+prompt;
        }

        public string Answer(string command,ConsoleArchive archive,string unknown)
        {
            KnockRequested=false;
            var parts=command.Split(new[]{' '},2);
            string arg=parts.Length==2 ? parts[1].Trim() : "";
            switch(parts[0])
            {
                case "pwd": return Path;
                case "ls": return List(Resolve(arg));
                case "cd":
                    string path=Resolve(arg);
                    if(Secret(path) && !Open) return Fail(locked);
                    if(!IsFolder(path)) return Fail(missing);
                    return Path=path;
                case "cat": return Read(Resolve(arg));
                case "key": return Key()+"\n"+Guide();
                case "hint": return active?.hint ?? Guide();
                case "recover":
                    if(active==null || active!=Next) return Key()+"\n"+Guide();
                    if(arg=="") return prompt;
                    if(active.answers==null || !active.answers.Any(a=>string.Equals(a,arg,StringComparison.OrdinalIgnoreCase))) return Fail(wrong);
                    active=null;
                    Save("Count",Count+1);
                    return restored+"\n"+Key()+"\n"+Guide();
                case "decrypt":
                    if(Open) return unlocked;
                    if(Next!=null) return Fail(Key()+"\n"+Guide());
                    string key=string.Concat(Puzzles.Select(f=>f.fragment));
                    if(key.Length==0 || !string.Equals(key,arg,StringComparison.OrdinalIgnoreCase)) return Fail(decrypt);
                    Save("Open",1);
                    return unlocked;
                case "help": return archive.Answer(command,unknown)+"\n"+help;
                case "status" when Passed(3) && !Open: return archive.Answer(command,unknown)+"\n"+notice;
                default: return archive.Answer(command,unknown);
            }
        }
    }
}

