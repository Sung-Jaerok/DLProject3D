using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Whisper;
using Whisper.Utils;

namespace Puzzle3D.Editor
{
    public static class WhisperSceneSetup
    {
        const string ModelFileName = "ggml-small.bin";
        const string PromptFileName = "whisper_initial_prompt.txt";

        public static void Attach(GameObject root)
        {
            if (root == null)
            {
                return;
            }

            WhisperManager whisper = root.GetComponent<WhisperManager>() ?? root.AddComponent<WhisperManager>();
            MicrophoneRecord microphone = root.GetComponent<MicrophoneRecord>() ?? root.AddComponent<MicrophoneRecord>();
            WhisperSpeechInput speech = root.GetComponent<WhisperSpeechInput>() ?? root.AddComponent<WhisperSpeechInput>();
            NaturalLanguageInput language = root.GetComponent<NaturalLanguageInput>();
            PuzzleSession session = root.GetComponent<PuzzleSession>();

            SerializedObject whisperObject = new SerializedObject(whisper);
            whisperObject.FindProperty("modelPath").stringValue = ModelFileName;
            whisperObject.FindProperty("isModelPathInStreamingAssets").boolValue = true;
            whisperObject.FindProperty("language").stringValue = "ko";
            whisperObject.FindProperty("translateToEnglish").boolValue = false;
            whisperObject.FindProperty("noContext").boolValue = true;
            whisperObject.FindProperty("useVad").boolValue = true;
            whisperObject.FindProperty("updatePrompt").boolValue = false;
            whisperObject.FindProperty("initialPrompt").stringValue = ReadPrompt();
            whisperObject.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject microphoneObject = new SerializedObject(microphone);
            microphoneObject.FindProperty("useVad").boolValue = false;
            microphoneObject.FindProperty("echo").boolValue = false;
            microphoneObject.FindProperty("frequency").intValue = 16000;
            microphoneObject.FindProperty("vadStop").boolValue = false;
            microphoneObject.FindProperty("chunksLengthSec").floatValue = 0.05f;
            microphoneObject.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject speechObject = new SerializedObject(speech);
            speechObject.FindProperty("_whisper").objectReferenceValue = whisper;
            speechObject.FindProperty("_microphone").objectReferenceValue = microphone;
            speechObject.FindProperty("_language").objectReferenceValue = language;
            speechObject.FindProperty("_session").objectReferenceValue = session;
            speechObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(root);
        }

        static string ReadPrompt()
        {
            string path = Path.Combine(Application.dataPath, "StreamingAssets", PromptFileName);
            if (!File.Exists(path))
            {
                Debug.LogError($"Whisper initial prompt 파일이 없습니다: {path}");
                return string.Empty;
            }

            return File.ReadAllText(path, Encoding.UTF8).Trim();
        }
    }
}
