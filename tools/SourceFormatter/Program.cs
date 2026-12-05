using Microsoft.CodeAnalysis;using Microsoft.CodeAnalysis.CSharp;
foreach(var file in args){var source=SyntaxFactory.ParseCompilationUnit(File.ReadAllText(file));if(source.ContainsDiagnostics)throw new Exception("Source contains parse diagnostics: "+file);File.WriteAllText(file,source.NormalizeWhitespace().ToFullString()+Environment.NewLine);Console.WriteLine("Formatted "+file);}
