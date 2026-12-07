using System;
using System.Text;
using UnityEngine;

namespace TornSignal
{
    [Serializable]
    public class ConsoleArchive
    {
        public LevelDefinition[] channels;
        [Serializable]
        public struct Entry
        {
            public string command;
            [Min(0)] public int requiredLevel;
            [TextArea(2,8)] public string response;
        }

        [Tooltip("Последний доступный вариант команды имеет приоритет. 0 — без условия.")]
        public Entry[] entries;
        public string empty = "Нет принятых передач.";
        public string locked = "Нет сигнала. Сначала восстановите канал.";
        public string usage = "Введите read и номер канала, например read 3.";
        public string header = "АРХИВ / ЭХО";
        public string hint = "Читать передачу: read <номер>";

        static bool Received(int n) => LevelProgress.Best("Level-" + n) > 0;

        public string Answer(string command, string unknown)
        {
            if (command == "archive")
            {
                var list = new StringBuilder();
                for (int i = 0; i < channels.Length; i++)
                    if (channels[i] && Received(i+1))
                        list.AppendLine($"{i+1:00}  {channels[i].title}");
                return list.Length == 0 ? empty : $"{header}\n{list}{hint}";
            }
            if (command == "read" || command.StartsWith("read ", StringComparison.Ordinal))
            {
                if (!int.TryParse(command.Substring(4), out int n) || n < 1 || n > channels.Length) return usage;
                var level = channels[n-1];
                if (!Received(n) || !level) return locked;
                var text = new StringBuilder($"{n:00}  {level.title}");
                if (level.pages == null || level.pages.Length == 0) return text.AppendLine().Append(level.transmission).ToString();
                foreach (var page in level.pages)
                    text.Append($"\n\n[ {page.sender} ] {page.meta}\n{page.body}");
                return text.ToString();
            }
            for (int i = entries.Length-1; i >= 0; i--)
            {
                var entry = entries[i];
                if (entry.command == command && (entry.requiredLevel == 0 || Received(entry.requiredLevel)))
                    return entry.response;
            }
            return unknown;
        }
    }
}
