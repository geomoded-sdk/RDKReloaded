#pragma once

#include <string>
#include <vector>

namespace rdk {

struct SystemMetric {
    std::string label;
    std::string value;
    bool verified;
};

class ISystemInformationProvider {
public:
    virtual ~ISystemInformationProvider() {}
    virtual std::vector<SystemMetric> collect(std::string* error) const = 0;
};

// Target adapters persist only dashboard-owned preferences. Console/system configuration is explicitly out of scope.
class IConfigurationStore {
public:
    virtual ~IConfigurationStore() {}
    virtual bool read(const std::string& key, std::string* value, std::string* error) const = 0;
    virtual bool write(const std::string& key, const std::string& value, std::string* error) = 0;
};

} // namespace rdk
