using UnityEngine;

public interface INodePanelView
{
    MapNode CurrentNode { get; }
    void SetCurrentNode(MapNode node);
    void SetBody(string text);
    void ClearButtons();
    void AddButton(string label, UnityEngine.Events.UnityAction action, bool interactable = true);
    void ClearFooterButtons();
    void AddFooterButton(string label, UnityEngine.Events.UnityAction action, bool interactable = true);
    void Show();
    void CompleteAndClose();
}
