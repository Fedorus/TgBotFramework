using TgBotFramework;
using TgBotFramework.Stages;

namespace EchoBotProject.Data
{
    public static class UserModelMapper
    {
        public static void MapModelToState(IUserState state, UserModel model)
        {
            state.Stage = model.Stage;
            state.Step = model.Step;
            state.LanguageCode = model.LanguageCode;
        }
        
        public static bool MapStateToModel(IUserState contextUserState, UserModel userDbObject)
        {
            bool result = false;
            if (userDbObject == null)
            {
                return false;
            }

            if (contextUserState.Stage != userDbObject.Stage)
            {
                userDbObject.Stage = contextUserState.Stage;
                result = true;
            }
            
            if (contextUserState.Step != userDbObject.Step)
            {
                userDbObject.Step = contextUserState.Step;
                result = true;
            }

            if (contextUserState.LanguageCode != userDbObject.LanguageCode)
            {
                userDbObject.LanguageCode = contextUserState.LanguageCode;
                result = true;
            }

            return result;
        }
    }
}