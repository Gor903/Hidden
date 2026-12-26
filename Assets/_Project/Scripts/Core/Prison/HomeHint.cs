using System.Collections.Generic;

namespace Hidden.Core
{
    // The line under the prison: what he promised, who owes him, or how the prison works when there is neither.
    public static class HomeHint
    {
        public static string Of(PlayerSave save, IReadOnlyList<string> levels)
        {
            string help = Help(save.Help, levels);
            string loan = Loan(save.Loan);
            if (help != null && loan != null) return help + "\n" + loan;
            return help ?? loan ?? Strings.Get(Strings.Key.PrisonHint);
        }

        // The number a player knows the level by, from 1.
        public static int LevelNumber(IReadOnlyList<string> levels, string level)
        {
            for (int i = 0; i < levels.Count; i++)
                if (levels[i] == level) return i + 1;
            return 0;
        }

        static string Help(HelpRecord help, IReadOnlyList<string> levels)
        {
            if (!help.Active) return null;
            string who = Roster.Name(help.Room);
            string thing = ThingCatalogue.Name(help.Thing);
            return help.Found ? Strings.Get(Strings.Key.HintBring, who, thing) : Strings.Get(Strings.Key.HintFind, who, thing, LevelNumber(levels, help.Level));
        }

        static string Loan(LoanRecord loan)
        {
            if (!loan.Active || loan.Due) return null;
            string who = Roster.Name(loan.Room);
            string back = MoneyText.Of(loan.Back);
            return loan.Left == 1 ? Strings.Get(Strings.Key.HintLoanLast, who, back) : Strings.Get(Strings.Key.HintLoan, who, back, loan.Left);
        }
    }
}
