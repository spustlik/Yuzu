using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;
using Yuzu.Common;

namespace edmGenerator
{
    public class CommandLine : CommandLineBase
    {
        public CommandLine(string[] args)
        {
            ParseArgs(args);
            Source = Strings.FirstOrDefault();
            if (String.IsNullOrEmpty(TargetPath))
                TargetPath = Path.GetDirectoryName(Source);
        }
        protected override void ParseSwitch(string nameLower, string value)
        {
            switch (nameLower)
            {
                case "target":
                    TargetPath = value;
                    break;
                case "database":
                    Database = value;
                    break;
                case "baseclass":
                    BaseClass = value;
                    break;
                case "verbose":
                    Verbose = true;
                    break;
                default:
                    throw new ApplicationException($"Unknwon switch {nameLower}");

            }
        }

        public string Source { get; }
        public string TargetPath { get; private set; }
        public string Database { get; private set; }
        public bool Verbose { get; private set; }
        public string BaseClass { get; private set; }
    }
}
