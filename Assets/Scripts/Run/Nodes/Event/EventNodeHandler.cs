public static class EventNodeHandler
{
    public static void Open(INodePanelView view, MapNode node, RunState run)
    {
        view.SetCurrentNode(node);
        EventDefinition evt = EventRegistry.GetRandom(run.seed + node.id * 13);
        view.SetBody($"{evt.title}\n\n{evt.body}\n\n当前金币: {run.gold}");
        view.ClearButtons();
        view.ClearFooterButtons();

        foreach (EventChoiceData choice in evt.choices)
        {
            EventChoiceData captured = choice;
            bool canChoose = EventChoiceRules.CanChoose(captured, run);
            view.AddButton(EventChoiceRules.GetButtonLabel(captured, run), () =>
            {
                if (!EventChoiceRules.CanChoose(captured, run))
                    return;

                foreach (EventEffectData effect in captured.effects)
                    EventEffectFactory.Apply(effect, run);

                view.CompleteAndClose();
            }, canChoose);
        }

        view.Show();
    }
}
