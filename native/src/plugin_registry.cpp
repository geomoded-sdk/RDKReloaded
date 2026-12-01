#include "rdk/plugins.h"

#include <algorithm>

namespace rdk {

bool PluginRegistry::register_service(IPluginService* service, std::string* error) {
    if (service == 0 || service->id().empty()) {
        if (error) *error = "A plugin must provide a non-empty identifier.";
        return false;
    }
    for (std::vector<IPluginService*>::const_iterator it = services_.begin(); it != services_.end(); ++it) {
        if ((*it)->id() == service->id()) {
            if (error) *error = "A plugin with this identifier is already registered.";
            return false;
        }
    }
    services_.push_back(service);
    if (error) error->clear();
    return true;
}

bool PluginRegistry::initialize_all(std::vector<std::string>* errors) {
    bool succeeded = true;
    for (std::vector<IPluginService*>::iterator it = services_.begin(); it != services_.end(); ++it) {
        std::string error;
        if (!(*it)->initialize(&error)) {
            succeeded = false;
            if (errors) errors->push_back((*it)->id() + ": " + error);
        }
    }
    return succeeded;
}

void PluginRegistry::shutdown_all() {
    for (std::vector<IPluginService*>::reverse_iterator it = services_.rbegin(); it != services_.rend(); ++it) (*it)->shutdown();
}

} // namespace rdk
